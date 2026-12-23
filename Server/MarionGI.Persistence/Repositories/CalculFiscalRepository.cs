using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class CalculFiscalRepository : ICalculFiscalRepository
{
    private readonly MarionDbContext _context;

    public CalculFiscalRepository(MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // PARAMÈTRES FISCAUX
    // ============================================================

    public async Task<List<ParametreFiscal>> ObtenirParametresFiscauxAsync(
        string codeRegime,
        TypeImpotFiscal typeImpot,
        int anneeFiscale,
        CancellationToken cancellationToken)
    {
        var debutAnnee = new DateTime(anneeFiscale, 1, 1);
        var finAnnee = debutAnnee.AddYears(1);

        return await _context.ParametresFiscaux
            .AsNoTracking()
            .Include(p => p.RegimeFiscal)
            .Where(p =>
                !p.EstSupprime &&
                p.AnneeFiscale == anneeFiscale &&
                p.TypeImpot == typeImpot &&
                p.DateDebutValidite < finAnnee &&
                (!p.DateFinValidite.HasValue ||
                 p.DateFinValidite.Value >= debutAnnee) &&
                (
                    p.RegimeFiscalId == null ||
                    (
                        p.RegimeFiscal != null &&
                        !p.RegimeFiscal.EstSupprime &&
                        p.RegimeFiscal.Code == codeRegime
                    )
                ))
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // VALEURS FISCALES DÉCLARATIVES
    // ============================================================

    public async Task<List<ValeurFiscaleBien>> ObtenirValeursDeclarativesAsync(
        Guid societeId,
        int anneeFiscale,
        TypeValeurFiscale typeValeur,
        CancellationToken cancellationToken)
    {
        return await _context.ValeursFiscalesBiens
            .AsNoTracking()
            .Include(v => v.BienImmobilier)
            .Where(v =>
                !v.EstSupprime &&
                v.AnneeFiscale == anneeFiscale &&
                v.TypeValeur == typeValeur &&
                v.BienImmobilier != null &&
                !v.BienImmobilier.EstSupprime &&
                v.BienImmobilier.SocieteId == societeId)
            .OrderBy(v => v.BienImmobilier.Reference)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // BIENS ACTIFS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<BienImmobilier>> ObtenirBiensActifsAsync(
        Guid societeId,
        CancellationToken cancellationToken)
    {
        return await _context.BiensImmobiliers
            .AsNoTracking()
            .Where(b =>
                !b.EstSupprime &&
                b.SocieteId == societeId)
            .OrderBy(b => b.Reference)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // LOYERS ENCAISSÉS PAR TRIMESTRE
    // ============================================================

    public async Task<Dictionary<int, decimal>> CalculerLoyersParTrimestreAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken)
    {
        var debutAnnee = new DateTime(anneeFiscale, 1, 1);
        var finAnnee = debutAnnee.AddYears(1);

        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                p.DatePaiement >= debutAnnee &&
                p.DatePaiement < finAnnee &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                p.Contrat.UniteLocative.BienImmobilier.SocieteId == societeId);

        var paiementSansType = await query.AnyAsync(
            p => p.TypePaiement == null,
            cancellationToken);

        if (paiementSansType)
        {
            throw new InvalidOperationException(
                "Un ou plusieurs paiements confirmés ne possèdent pas de type de paiement.");
        }

        var paiementsLoyers = query.Where(
            p => p.TypePaiement == TypePaiement.Loyer);

        var ventilationInvalide = await paiementsLoyers.AnyAsync(
            p =>
                !p.MontantLoyerEncaisse.HasValue ||
                !p.MontantChargesLocativesEncaisse.HasValue ||
                p.MontantLoyerEncaisse.Value < 0m ||
                p.MontantChargesLocativesEncaisse.Value < 0m ||
                p.MontantLoyerEncaisse.Value +
                p.MontantChargesLocativesEncaisse.Value != p.Montant,
            cancellationToken);

        if (ventilationInvalide)
        {
            throw new InvalidOperationException(
                "Un ou plusieurs paiements de loyer présentent une ventilation invalide entre loyer et charges locatives.");
        }

        var paiements = await paiementsLoyers
            .Select(p => new
            {
                p.DatePaiement,
                MontantLoyer = p.MontantLoyerEncaisse!.Value
            })
            .ToListAsync(cancellationToken);

        var resultats = paiements
            .GroupBy(p => ((p.DatePaiement.Month - 1) / 3) + 1)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(p => p.MontantLoyer));

        for (var trimestre = 1; trimestre <= 4; trimestre++)
        {
            if (!resultats.ContainsKey(trimestre))
            {
                resultats[trimestre] = 0m;
            }
        }

        return resultats;
    }

    // ============================================================
    // RÉCUPÉRER UNE DÉCLARATION
    // ============================================================

    public async Task<DeclarationFiscale?> ObtenirDeclarationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken)
    {
        return await _context.DeclarationsFiscales
            .FirstOrDefaultAsync(d =>
                d.Id == declarationId &&
                d.SocieteId == societeId &&
                !d.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // OPTION DE DÉDUCTION
    // ============================================================

    public async Task<OptionDeductionFiscale?> ObtenirOptionDeductionAsync(
        Guid optionId,
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken)
    {
        return await _context.OptionsDeductionFiscales
            .AsNoTracking()
            .FirstOrDefaultAsync(o =>
                o.Id == optionId &&
                o.SocieteId == societeId &&
                o.AnneeFiscale == anneeFiscale &&
                !o.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // VÉRIFIER L'EXISTENCE D'UN BIEN
    // ============================================================

    public async Task<bool> BienExisteAsync(
        Guid bienImmobilierId,
        Guid societeId,
        CancellationToken cancellationToken)
    {
        return await _context.BiensImmobiliers
            .AsNoTracking()
            .AnyAsync(b =>
                b.Id == bienImmobilierId &&
                b.SocieteId == societeId &&
                !b.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // CALCULER LES LOYERS BRUTS EFFECTIVEMENT ENCAISSÉS
    // ============================================================

    public async Task<decimal> CalculerTotalLoyersAsync(
        Guid societeId,
        int anneeFiscale,
        Guid? bienImmobilierId,
        CancellationToken cancellationToken)
    {
        var debutAnnee = new DateTime(anneeFiscale, 1, 1);
        var debutAnneeSuivante = debutAnnee.AddYears(1);

        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                p.StatutTransaction == StatutTransaction.Confirme &&
                p.DatePaiement >= debutAnnee &&
                p.DatePaiement < debutAnneeSuivante &&
                !p.EstSupprime &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                p.Contrat.UniteLocative.BienImmobilier.SocieteId == societeId);

        if (bienImmobilierId.HasValue)
        {
            query = query.Where(p =>
                p.Contrat.UniteLocative.BienImmobilierId ==
                bienImmobilierId.Value);
        }

        var paiementSansType = await query.AnyAsync(
            p => p.TypePaiement == null,
            cancellationToken);

        if (paiementSansType)
        {
            throw new InvalidOperationException(
                $"Impossible de calculer les revenus fonciers de {anneeFiscale} : " +
                "un ou plusieurs paiements confirmés ne possèdent pas de type " +
                "de paiement. Ces paiements historiques doivent être régularisés.");
        }

        var paiementsLoyers = query.Where(
            p => p.TypePaiement == TypePaiement.Loyer);

        var paiementLoyerNonVentile = await paiementsLoyers.AnyAsync(
            p =>
                p.MontantLoyerEncaisse == null ||
                p.MontantChargesLocativesEncaisse == null ||
                p.MontantLoyerEncaisse < 0m ||
                p.MontantChargesLocativesEncaisse < 0m ||
                p.MontantLoyerEncaisse +
                p.MontantChargesLocativesEncaisse != p.Montant,
            cancellationToken);

        if (paiementLoyerNonVentile)
        {
            throw new InvalidOperationException(
                $"Impossible de calculer les revenus fonciers de {anneeFiscale} : " +
                "un ou plusieurs paiements de loyer confirmés ne possèdent pas " +
                "une ventilation fiable. Ces paiements doivent être régularisés.");
        }

        return await paiementsLoyers.SumAsync(
            p => p.MontantLoyerEncaisse!.Value,
            cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES CHARGES RETENUES DANS UNE DÉCLARATION
    // ============================================================

    public async Task<List<DeclarationChargeBien>> ObtenirChargesRetenuesAsync(
        Guid declarationId,
        Guid societeId,
        int anneeFiscale,
        Guid? bienImmobilierId,
        CancellationToken cancellationToken)
    {
        var debutAnnee = new DateTime(anneeFiscale, 1, 1);
        var debutAnneeSuivante = debutAnnee.AddYears(1);

        var query = _context.DeclarationsChargesBiens
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c =>
                c.DeclarationFiscaleId == declarationId &&
                !c.EstSupprime &&
                !c.DeclarationFiscale.EstSupprime &&
                c.DeclarationFiscale.SocieteId == societeId &&
                c.DeclarationFiscale.AnneeFiscale == anneeFiscale &&
                !c.ChargeBien.EstSupprime &&
                !c.ChargeBien.BienImmobilier.EstSupprime &&
                c.ChargeBien.BienImmobilier.SocieteId == societeId &&
                c.DateDepense >= debutAnnee &&
                c.DateDepense < debutAnneeSuivante);

        if (bienImmobilierId.HasValue)
        {
            query = query.Where(c =>
                c.ChargeBien.BienImmobilierId == bienImmobilierId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    // ============================================================
    // ENREGISTRER LES MODIFICATIONS
    // ============================================================

    public async Task EnregistrerAsync(
        CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LA VALEUR FISCALE OFFICIELLE D'UN BIEN
    // ============================================================

    public async Task<ValeurFiscaleBien?> ObtenirValeurFiscaleOfficielleAsync(
        Guid bienImmobilierId,
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken)
    {
        var valeurs = await _context.ValeursFiscalesBiens
            .AsNoTracking()
            .Where(v =>
                !v.EstSupprime &&
                v.BienImmobilierId == bienImmobilierId &&
                v.AnneeFiscale == anneeFiscale &&
                v.TypeValeur == TypeValeurFiscale.Officielle &&
                !v.BienImmobilier.EstSupprime &&
                v.BienImmobilier.SocieteId == societeId)
            .Take(2)
            .ToListAsync(cancellationToken);

        if (valeurs.Count > 1)
        {
            throw new InvalidOperationException(
                $"Plusieurs valeurs fiscales officielles existent pour le bien " +
                $"et l'année {anneeFiscale}. Veuillez régulariser ces données.");
        }

        return valeurs.SingleOrDefault();
    }

    // ============================================================
    // REMPLACER LES BIENS RETENUS DANS UNE DÉCLARATION
    // ============================================================

    public async Task RemplacerBiensRetenusAsync(
        Guid declarationId,
        IReadOnlyCollection<DeclarationBienFiscal> biensRetenus,
        CancellationToken cancellationToken)
    {
        if (declarationId == Guid.Empty)
        {
            throw new ArgumentException(
                "L'identifiant de la déclaration est obligatoire.",
                nameof(declarationId));
        }

        ArgumentNullException.ThrowIfNull(biensRetenus);

        // 1. Vérifier que la déclaration existe et est active.

        var declaration = await _context.DeclarationsFiscales
            .FirstOrDefaultAsync(d =>
                d.Id == declarationId &&
                !d.EstSupprime,
                cancellationToken);

        if (declaration == null)
        {
            throw new InvalidOperationException(
                "La déclaration fiscale est introuvable ou supprimée.");
        }

        if (declaration.TypeImpot != TypeImpotFiscal.ProprieteFonciere ||
            declaration.BienImmobilierId.HasValue)
        {
            throw new InvalidOperationException(
                "Les biens retenus ne peuvent être remplacés que pour une déclaration globale de propriété foncière.");
        }

        // 2. Valider les nouvelles lignes avant toute modification.

        foreach (var bienRetenu in biensRetenus)
        {
            if (bienRetenu == null)
            {
                throw new InvalidOperationException(
                    "Une ligne de bien retenu ne peut pas être nulle.");
            }

            if (bienRetenu.DeclarationFiscaleId != declarationId)
            {
                throw new InvalidOperationException(
                    "Un bien retenu ne correspond pas à la déclaration fiscale.");
            }

            if (bienRetenu.BienImmobilierId == Guid.Empty ||
                bienRetenu.ValeurFiscaleBienId == Guid.Empty)
            {
                throw new InvalidOperationException(
                    "Les identifiants du bien et de sa valeur fiscale sont obligatoires.");
            }

            if (bienRetenu.MontantValeurRetenue <= 0m)
            {
                throw new InvalidOperationException(
                    "Le montant de la valeur fiscale retenue doit être supérieur à zéro.");
            }

            if (!Enum.IsDefined(typeof(TypeValeurFiscale),
                    bienRetenu.TypeValeurRetenue))
            {
                throw new InvalidOperationException(
                    "Le type de valeur fiscale retenue est invalide.");
            }
        }

        // 3. Refuser les doublons de biens.

        var doublons = biensRetenus
            .GroupBy(b => b.BienImmobilierId)
            .Any(g => g.Count() > 1);

        if (doublons)
        {
            throw new InvalidOperationException(
                "Un même bien immobilier ne peut apparaître plusieurs fois dans une déclaration.");
        }

        // 4. Vérifier les biens et les valeurs fiscales en base.
        // Chaque valeur doit appartenir au bien indiqué,
        // à la société de la déclaration et à son année fiscale.

        var valeursIds = biensRetenus
            .Select(b => b.ValeurFiscaleBienId)
            .Distinct()
            .ToList();

        var valeursExistantes = await _context.ValeursFiscalesBiens
            .AsNoTracking()
            .Where(v =>
                valeursIds.Contains(v.Id) &&
                !v.EstSupprime &&
                v.AnneeFiscale == declaration.AnneeFiscale &&
                v.TypeValeur == TypeValeurFiscale.Estimee &&
                v.BienImmobilier != null &&
                !v.BienImmobilier.EstSupprime &&
                v.BienImmobilier.SocieteId == declaration.SocieteId)
            .Select(v => new
            {
                v.Id,
                v.BienImmobilierId,
                v.Montant,
                v.TypeValeur
            })
            .ToListAsync(cancellationToken);

        if (valeursExistantes.Count != biensRetenus.Count)
        {
            throw new InvalidOperationException(
                "Une ou plusieurs valeurs fiscales retenues sont introuvables, supprimées ou ne correspondent pas à la société et à l'année de la déclaration.");
        }

        var valeursParId = valeursExistantes.ToDictionary(v => v.Id);

        foreach (var bienRetenu in biensRetenus)
        {
            if (!valeursParId.TryGetValue(
                    bienRetenu.ValeurFiscaleBienId,
                    out var valeur))
            {
                throw new InvalidOperationException(
                    "La valeur fiscale associée à un bien retenu est introuvable.");
            }

            if (valeur.BienImmobilierId != bienRetenu.BienImmobilierId)
            {
                throw new InvalidOperationException(
                    "La valeur fiscale retenue n'appartient pas au bien immobilier indiqué.");
            }

            if (valeur.Montant != bienRetenu.MontantValeurRetenue ||
                valeur.TypeValeur != bienRetenu.TypeValeurRetenue)
            {
                throw new InvalidOperationException(
                    "Les informations de la valeur fiscale retenue ne correspondent plus à la valeur enregistrée.");
            }
        }

        // 5. Récupérer les anciennes lignes actives.

        var anciennesLignes = await _context.DeclarationsBiensFiscaux
            .Where(d =>
                d.DeclarationFiscaleId == declarationId &&
                !d.EstSupprime)
            .ToListAsync(cancellationToken);

        // 6. Supprimer logiquement les anciennes lignes.

        var dateSuppression = DateTime.UtcNow;

        foreach (var ancienneLigne in anciennesLignes)
        {
            ancienneLigne.EstSupprime = true;
            ancienneLigne.DateSuppression = dateSuppression;
        }

        // 7. Ajouter les nouvelles lignes.

        await _context.DeclarationsBiensFiscaux.AddRangeAsync(
            biensRetenus,
            cancellationToken);
    }
}
