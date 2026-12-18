using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

public class RapportResultatFiscalRepository
    : IRapportResultatFiscalRepository
{
    private readonly MarionDbContext _context;

    public RapportResultatFiscalRepository(MarionDbContext context)
    {
        _context = context
            ?? throw new ArgumentNullException(nameof(context));
    }

    // ============================================================
    // 1. TOTAL DES LOYERS EFFECTIVEMENT ENCAISSÉS
    // ============================================================

    public async Task<decimal> ObtenirTotalLoyersEncaissesAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                p.DatePaiement >= debut &&
                p.DatePaiement < dateFinExclusive &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                p.Contrat.UniteLocative.BienImmobilier.SocieteId
                    == societeId);

        var paiementSansType = await query.AnyAsync(
            p => p.TypePaiement == null,
            cancellationToken);

        if (paiementSansType)
        {
            throw new InvalidOperationException(
                $"Impossible de calculer les loyers du " +
                $"{dateDebut:dd/MM/yyyy} au {dateFin:dd/MM/yyyy} : " +
                "un ou plusieurs paiements confirmés ne possèdent pas " +
                "de type de paiement.");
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
                "Un ou plusieurs paiements de loyer présentent " +
                "une ventilation invalide entre loyer et charges locatives.");
        }

        return await paiementsLoyers.SumAsync(
            p => p.MontantLoyerEncaisse!.Value,
            cancellationToken);
    }

    // ============================================================
    // 2. CHARGES FISCALEMENT ADMISSIBLES
    // ============================================================

    public async Task<List<DeclarationChargeBien>>
        ObtenirChargesAdmissiblesAsync(
            Guid societeId,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        return await _context.DeclarationsChargesBiens
            .AsNoTracking()
            .Include(c => c.ChargeBien)
            .Where(c =>
                !c.EstSupprime &&

                !c.DeclarationFiscale.EstSupprime &&
                c.DeclarationFiscale.SocieteId == societeId &&

                !c.ChargeBien.EstSupprime &&
                !c.ChargeBien.BienImmobilier.EstSupprime &&
                c.ChargeBien.BienImmobilier.SocieteId == societeId &&

                c.DateDepense >= debut &&
                c.DateDepense < dateFinExclusive &&

                (
                    c.StatutDeductibilite ==
                        StatutDeductibilite.Deductible ||

                    c.StatutDeductibilite ==
                        StatutDeductibilite.PartiellementDeductible
                ) &&

                c.MontantDeductibleFiscalement.HasValue &&
                c.MontantDeductibleFiscalement.Value > 0m
            )
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // 3. DÉCLARATIONS FISCALES
    // ============================================================

    public async Task<List<DeclarationFiscale>>
        ObtenirDeclarationsFiscalesAsync(
            Guid societeId,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var anneeDebut = dateDebut.Year;
        var anneeFin = dateFin.Year;

        return await _context.DeclarationsFiscales
            .AsNoTracking()
            .Include(d => d.Reglements.Where(r => !r.EstSupprime))
            .Where(d =>
                !d.EstSupprime &&
                d.SocieteId == societeId &&
                d.AnneeFiscale >= anneeDebut &&
                d.AnneeFiscale <= anneeFin)
            .OrderBy(d => d.TypeImpot)
            .ThenBy(d => d.DateEcheance)
            .ToListAsync(cancellationToken);
    }



    // ============================================================
    // 4. RÈGLEMENTS FISCAUX
    // ============================================================


    public async Task<List<ReglementFiscal>>
        ObtenirReglementsFiscalAsync(
            Guid societeId,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        return await _context.ReglementsFiscaux
            .AsNoTracking()
            .Include(r => r.DeclarationFiscale)
            .Where(r =>
                !r.EstSupprime &&
                !r.DeclarationFiscale.EstSupprime &&
                r.DeclarationFiscale.SocieteId == societeId &&
                r.DatePaiement >= debut &&
                r.DatePaiement < dateFinExclusive)
            .OrderBy(r => r.DatePaiement)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // 5. VALEURS FISCALES DES BIENS IMMOBILIERS
    // ============================================================

    public async Task<List<ValeurFiscaleBien>>
        ObtenirValeursFiscalesBiensAsync(
            Guid societeId,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var anneeDebut = dateDebut.Year;
        var anneeFin = dateFin.Year;

        return await _context.ValeursFiscalesBiens
            .AsNoTracking()
            .Include(v => v.BienImmobilier)
            .Where(v =>
                !v.EstSupprime &&
                v.AnneeFiscale >= anneeDebut &&
                v.AnneeFiscale <= anneeFin &&
                !v.BienImmobilier.EstSupprime &&
                v.BienImmobilier.SocieteId == societeId)
            .OrderBy(v => v.AnneeFiscale)
            .ThenBy(v => v.BienImmobilier.Nom)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // 6. PARAMÈTRES FISCAUX DU RÉGIME
    // ============================================================

    public async Task<List<ParametreFiscal>>
        ObtenirParametresFiscauxAsync(
            string codeRegime,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        var anneeDebut = dateDebut.Year;
        var anneeFin = dateFin.Year;

        return await _context.ParametresFiscaux
            .AsNoTracking()
            .Include(p => p.RegimeFiscal)
            .Where(p =>
                !p.EstSupprime &&
                p.AnneeFiscale >= anneeDebut &&
                p.AnneeFiscale <= anneeFin &&

                p.DateDebutValidite < dateFinExclusive &&
                (
                    !p.DateFinValidite.HasValue ||
                    p.DateFinValidite.Value >= debut
                ) &&

                (
                    p.RegimeFiscalId == null ||
                    (
                        p.RegimeFiscal != null &&
                        !p.RegimeFiscal.EstSupprime &&
                        p.RegimeFiscal.Code == codeRegime
                    )
                )
            )
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // 7. CHARGES RÉELLES EFFECTIVEMENT PAYÉES
    // ============================================================

    public async Task<List<ChargeBien>>
        ObtenirChargesReellesPayeesAsync(
            Guid societeId,
            DateTime dateDebut,
            DateTime dateFin,
            CancellationToken cancellationToken)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        return await _context.ChargesBiens
            .AsNoTracking()
            .Include(c => c.BienImmobilier)

            // Seuls les paiements actifs de la période sont chargés.
            .Include(c => c.Paiements.Where(p =>
                !p.EstSupprime &&
                p.DatePaiement >= debut &&
                p.DatePaiement < dateFinExclusive))

            .Where(c =>
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId &&

                c.Paiements.Any(p =>
                    !p.EstSupprime &&
                    p.DatePaiement >= debut &&
                    p.DatePaiement < dateFinExclusive)
            )
            .OrderBy(c => c.DateDepense)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // 8. NOM DE LA SOCIÉTÉ
    // ============================================================

    public async Task<string> ObtenirNomSocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken)
    {
        var societe = await _context.Societes
            .AsNoTracking()
            .Where(s =>
                s.Id == societeId &&
                !s.EstSupprime)
            .Select(s => new
            {
                s.TypePersonne,
                s.Nom,
                s.Prenom
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (societe == null)
        {
            throw new InvalidOperationException(
                $"Aucun propriétaire actif trouvé pour l'identifiant {societeId}.");
        }

        var nomAffichage =
            societe.TypePersonne == TypePersonne.PersonnePhysique
                ? $"{societe.Prenom} {societe.Nom}".Trim()
                : societe.Nom.Trim();

        if (string.IsNullOrWhiteSpace(nomAffichage))
        {
            throw new InvalidOperationException(
                "Le nom du propriétaire n'est pas renseigné.");
        }

        return nomAffichage;
    }
}