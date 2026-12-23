using MarionGI.Application.Dtos;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class CalculFiscalService : ICalculFiscalService
{
    private readonly ICalculFiscalRepository _repository;

    // Paramètres des revenus fonciers.
    private const string CodeRegimeFiscal = "IRPP_FONCIER";
    private const string CodeTauxImpot = "RF_TAUX_LIBERATOIRE";
    private const string CodeTauxCac = "RF_CAC";

    // Paramètre de la propriété foncière.
    private const string CodeTauxImpotPropriete = "TF_TAUX_PROPRIETE";

    public CalculFiscalService(ICalculFiscalRepository repository)
    {
        _repository = repository;
    }

    // ============================================================
    // POINT D'ENTRÉE : ORIENTATION SELON LE TYPE D'IMPÔT
    // ============================================================

    public async Task<CalculFiscalResponse> CalculerDeclarationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken)
    {
        var declaration = await _repository.ObtenirDeclarationAsync(
            declarationId,
            societeId,
            cancellationToken);

        if (declaration == null)
        {
            throw new InvalidOperationException(
                "La déclaration fiscale est introuvable.");
        }

        return declaration.TypeImpot switch
        {
            TypeImpotFiscal.RevenusFonciers =>
                await CalculerRevenusFonciersAsync(
                    declaration,
                    societeId,
                    cancellationToken),

            TypeImpotFiscal.ProprieteFonciere =>
                await CalculerProprieteFonciereAsync(
                    declaration,
                    societeId,
                    cancellationToken),

            _ => throw new InvalidOperationException(
                "Ce type d'impôt ne possède pas encore de calcul fiscal.")
        };
    }

    // ============================================================
    // 1. CALCUL DES REVENUS FONCIERS
    // ============================================================


    private async Task<CalculFiscalResponse> CalculerRevenusFonciersAsync(
        DeclarationFiscale declaration,
        Guid societeId,
        CancellationToken cancellationToken)
    {
        if (declaration.BienImmobilierId.HasValue)
        {
            throw new InvalidOperationException(
                "La déclaration de revenus fonciers doit être globale à la société.");
        }

        // 1. Vérifier l'option annuelle de déduction.

        if (!declaration.OptionDeductionFiscaleId.HasValue)
        {
            throw new InvalidOperationException(
                "Aucune option de déduction fiscale n'est associée à cette déclaration.");
        }

        var option = await _repository.ObtenirOptionDeductionAsync(
            declaration.OptionDeductionFiscaleId.Value,
            societeId,
            declaration.AnneeFiscale,
            cancellationToken);

        if (option == null)
        {
            throw new InvalidOperationException(
                "L'option de déduction fiscale est introuvable ou ne correspond pas à la société et à l'année fiscale.");
        }

        var modeDeduction = option.ModeDeduction;

        if (!Enum.IsDefined(typeof(ModeDeductionCharges), modeDeduction))
        {
            throw new InvalidOperationException(
                "Le mode de déduction fiscale est invalide.");
        }

        // 2. Récupérer les loyers effectivement encaissés.

        var loyersParTrimestre =
            await _repository.CalculerLoyersParTrimestreAsync(
                societeId,
                declaration.AnneeFiscale,
                cancellationToken);

        var totalLoyersBruts = loyersParTrimestre.Values.Sum();

        if (totalLoyersBruts < 0m)
        {
            throw new InvalidOperationException(
                "Le total des loyers encaissés ne peut pas être négatif.");
        }

        // 3. Récupérer les paramètres fiscaux applicables.

        var parametres = await _repository.ObtenirParametresFiscauxAsync(
            CodeRegimeFiscal,
            TypeImpotFiscal.RevenusFonciers,
            declaration.AnneeFiscale,
            cancellationToken);

        if (parametres == null || parametres.Count == 0)
        {
            throw new InvalidOperationException(
                $"Aucun paramètre fiscal n'est disponible pour les revenus fonciers de l'année {declaration.AnneeFiscale}.");
        }

        var parametreImpot = ObtenirParametreUnique(
            parametres,
            CodeTauxImpot,
            TypeImpotFiscal.RevenusFonciers);

        var parametreCac = ObtenirParametreUnique(
            parametres,
            CodeTauxCac,
            TypeImpotFiscal.RevenusFonciers);

        var tauxImpot = ConvertirTaux(parametreImpot);
        var tauxCac = ConvertirTaux(parametreCac);

        // 4. Calculer les charges selon l'option choisie.

        decimal chargesReellesDeclarees = 0m;
        decimal chargesReellesAdmissibles = 0m;
        decimal chargesForfaitaires = 0m;
        decimal chargesDeductibles = 0m;

        if (modeDeduction == ModeDeductionCharges.FraisReels)
        {
            var chargesRetenues =
                await _repository.ObtenirChargesRetenuesAsync(
                    declaration.Id,
                    societeId,
                    declaration.AnneeFiscale,
                    null,
                    cancellationToken);

            var chargeInvalide = chargesRetenues.Any(c =>
                (
                    c.StatutDeductibilite !=
                        StatutDeductibilite.Deductible &&
                    c.StatutDeductibilite !=
                        StatutDeductibilite.PartiellementDeductible
                )
                ||
                !c.MontantDeductibleFiscalement.HasValue
                ||
                c.MontantDeductibleFiscalement.Value <= 0m
                ||
                c.MontantRetenu <= 0m
                ||
                c.MontantRetenu >
                    c.MontantDeductibleFiscalement.Value
                ||
                c.MontantRetenu > c.MontantTTC
                ||
                c.MontantDeductibleFiscalement.Value > c.MontantTTC
                ||
                c.MontantTTC < 0m);

            if (chargeInvalide)
            {
                throw new InvalidOperationException(
                    "Une ou plusieurs charges présentent un statut ou un montant fiscalement admissible invalide. Vérifiez notamment que le montant retenu et le montant déductible ne dépassent pas le montant TTC.");
            }

            chargesReellesDeclarees =
                chargesRetenues.Sum(c => c.MontantTTC);

            chargesReellesAdmissibles =
                chargesRetenues.Sum(c => c.MontantRetenu);

            chargesDeductibles = chargesReellesAdmissibles;
        }
        else if (modeDeduction ==
                 ModeDeductionCharges.Forfait30Pourcent)
        {
            chargesForfaitaires = Math.Round(
                totalLoyersBruts * 0.30m,
                2,
                MidpointRounding.AwayFromZero);

            chargesDeductibles = chargesForfaitaires;
        }
        else
        {
            throw new InvalidOperationException(
                "Le mode de déduction fiscale n'est pas pris en charge.");
        }

        // 5. Calculer le revenu net foncier.

        var revenuNetFoncier = Math.Max(
            0m,
            totalLoyersBruts - chargesDeductibles);

        // 6. Calculer l'impôt principal et les CAC.

        var baseImposable = revenuNetFoncier;

        var montantImpotPrincipal = Math.Round(
            baseImposable * tauxImpot,
            2,
            MidpointRounding.AwayFromZero);

        var montantCac = Math.Round(
            montantImpotPrincipal * tauxCac,
            2,
            MidpointRounding.AwayFromZero);

        var montantImpotTotal = Math.Round(
            montantImpotPrincipal + montantCac,
            2,
            MidpointRounding.AwayFromZero);

        // 7. Vérifier les acomptes déjà versés.

        var acomptesVerses = declaration.AcomptesVerses ?? 0m;

        if (acomptesVerses < 0m)
        {
            throw new InvalidOperationException(
                "Le montant des paiements fiscaux déjà effectués ne peut pas être négatif.");
        }

        var soldeImpot = Math.Round(
            montantImpotTotal - acomptesVerses,
            2,
            MidpointRounding.AwayFromZero);

        // 8. Enregistrer les résultats.

        declaration.OptionDeductionFiscaleId = option.Id;
        declaration.ModeDeduction = modeDeduction;

        declaration.TotalLoyersBruts = totalLoyersBruts;
        declaration.ChargesForfaitaires = chargesForfaitaires;

        declaration.ChargesReellesDeclarees =
            chargesReellesDeclarees;

        declaration.ChargesReellesAdmissibles =
            chargesReellesAdmissibles;

        declaration.RevenuNetFoncier = revenuNetFoncier;
        declaration.BaseImposable = baseImposable;

        declaration.TauxImpotApplique = tauxImpot;
        declaration.MontantImpotPrincipal = montantImpotPrincipal;

        declaration.TauxCac = tauxCac;
        declaration.MontantCac = montantCac;

        declaration.CodeRegleTauxImpot =
            parametreImpot.CodeRegle;

        declaration.ReferenceLegaleTauxImpot =
            parametreImpot.ReferenceLegale;

        declaration.CodeRegleTauxCac =
            parametreCac.CodeRegle;

        declaration.ReferenceLegaleTauxCac =
            parametreCac.ReferenceLegale;

        declaration.MontantImpot = montantImpotTotal;

        declaration.AcomptesVerses = acomptesVerses;
        declaration.SoldeImpot = soldeImpot;

        declaration.DateCalcul = DateTime.UtcNow;

        await _repository.EnregistrerAsync(cancellationToken);

        // 9. Retourner le résultat du calcul.

        return new CalculFiscalResponse
        {
            Message = "Le calcul des revenus fonciers a été effectué avec succès.",

            Id = declaration.Id,
            AnneeFiscale = declaration.AnneeFiscale,
            TypeImpot = declaration.TypeImpot,
            BienImmobilierId = declaration.BienImmobilierId,

            ModeDeduction = declaration.ModeDeduction,

            TotalLoyersBruts = declaration.TotalLoyersBruts,
            ChargesForfaitaires = declaration.ChargesForfaitaires,
            ChargesReellesDeclarees = declaration.ChargesReellesDeclarees,
            ChargesReellesAdmissibles = declaration.ChargesReellesAdmissibles,

            RevenuNetFoncier = declaration.RevenuNetFoncier,
            BaseImposable = declaration.BaseImposable,

            MontantImpotPrincipal = declaration.MontantImpotPrincipal,
            TauxCac = declaration.TauxCac,
            MontantCac = declaration.MontantCac,

            MontantImpot = declaration.MontantImpot,
            AcomptesVerses = declaration.AcomptesVerses,
            SoldeImpot = declaration.SoldeImpot,

            DateCalcul = declaration.DateCalcul
        };
    }


    // ============================================================
    // 2. CALCUL DE LA PROPRIÉTÉ FONCIÈRE
    // ============================================================

    private async Task<CalculFiscalResponse> CalculerProprieteFonciereAsync(
    DeclarationFiscale declaration,
    Guid societeId,
    CancellationToken cancellationToken)
    {
        // ==========================================================
        // 1. Vérifier la déclaration
        // ==========================================================

        if (declaration.BienImmobilierId.HasValue)
        {
            throw new InvalidOperationException(
                "La déclaration de propriété foncière doit être globale.");
        }

        // Le barème utilisé ici est celui de 2026.
        // Ne pas appliquer automatiquement ce barème aux autres années.
        if (declaration.AnneeFiscale != 2026)
        {
            throw new InvalidOperationException(
                "Le barème progressif implémenté est uniquement disponible pour 2026.");
        }

        // ==========================================================
        // 2. Récupérer tous les biens actifs de la société
        // ==========================================================

        var biens = await _repository.ObtenirBiensActifsAsync(
            societeId,
            cancellationToken);

        if (biens == null || biens.Count == 0)
        {
            throw new InvalidOperationException(
                "Aucun bien immobilier actif n'est enregistré pour cette société.");
        }

        var biensParId = biens.ToDictionary(b => b.Id);

        // ==========================================================
        // 3. Récupérer les valeurs estimées pour 2026
        // ==========================================================

        var valeurs = await _repository.ObtenirValeursDeclarativesAsync(
            societeId,
            declaration.AnneeFiscale,
            TypeValeurFiscale.Estimee,
            cancellationToken);

        if (valeurs == null || valeurs.Count == 0)
        {
            throw new InvalidOperationException(
                "Aucune valeur fiscale estimée n'est enregistrée pour 2026.");
        }

        // Vérifier les valeurs associées à des biens actifs.
        // Le repository doit déjà filtrer les biens supprimés
        // et les sociétés étrangères.

        var valeursParBien = valeurs
            .GroupBy(v => v.BienImmobilierId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // ==========================================================
        // 4. Vérifier que chaque bien possède exactement une valeur
        // ==========================================================

        var biensSansValeur = biens
            .Where(b =>
                !valeursParBien.ContainsKey(b.Id))
            .ToList();

        if (biensSansValeur.Count > 0)
        {
            var references = string.Join(
                ", ",
                biensSansValeur.Select(b => b.Reference));

            throw new InvalidOperationException(
                "Certains biens ne possèdent aucune valeur fiscale estimée " +
                $"pour 2026 : {references}.");
        }

        var valeursEnDouble = valeursParBien
            .Where(g => g.Value.Count > 1)
            .Select(g => g.Key)
            .ToList();

        if (valeursEnDouble.Count > 0)
        {
            throw new InvalidOperationException(
                "Plusieurs valeurs fiscales estimées existent pour un même bien " +
                "et une même année fiscale.");
        }

        // ==========================================================
        // 5. Vérifier la cohérence des valeurs fiscales
        // ==========================================================

        foreach (var valeur in valeurs)
        {
            if (!biensParId.ContainsKey(valeur.BienImmobilierId))
            {
                throw new InvalidOperationException(
                    "Une valeur fiscale est associée à un bien qui ne figure " +
                    "pas dans le patrimoine actif de la société.");
            }

            if (valeur.Montant <= 0m)
            {
                throw new InvalidOperationException(
                    "Toutes les valeurs fiscales doivent être supérieures à zéro.");
            }

            if (valeur.AnneeFiscale != declaration.AnneeFiscale ||
                valeur.TypeValeur != TypeValeurFiscale.Estimee)
            {
                throw new InvalidOperationException(
                    "Une valeur fiscale ne correspond pas à l'année ou au type attendu.");
            }
        }

        // ==========================================================
        // 6. Construire la photographie des biens retenus
        // ==========================================================

        var biensRetenus = valeurs
            .Select(v => new DeclarationBienFiscal
            {
                Id = Guid.NewGuid(),

                DeclarationFiscaleId = declaration.Id,

                BienImmobilierId = v.BienImmobilierId,

                ValeurFiscaleBienId = v.Id,

                MontantValeurRetenue = v.Montant,

                TypeValeurRetenue = v.TypeValeur
            })
            .ToList();

        // ==========================================================
        // 7. Calculer la base imposable globale
        // ==========================================================

        var baseImposable = biensRetenus.Sum(
            b => b.MontantValeurRetenue);

        if (baseImposable <= 0m)
        {
            throw new InvalidOperationException(
                "La valeur totale du patrimoine immobilier doit être supérieure à zéro.");
        }

        // ==========================================================
        // 8. Récupérer le paramètre fiscal de la première tranche
        // ==========================================================

        var parametres = await _repository.ObtenirParametresFiscauxAsync(
            string.Empty,
            TypeImpotFiscal.ProprieteFonciere,
            declaration.AnneeFiscale,
            cancellationToken);

        if (parametres == null || parametres.Count == 0)
        {
            throw new InvalidOperationException(
                "Aucun paramètre fiscal n'est configuré pour la propriété foncière.");
        }

        var parametreImpot = ObtenirParametreUnique(
            parametres,
            CodeTauxImpotPropriete,
            TypeImpotFiscal.ProprieteFonciere);

        var tauxPremiereTranche = ConvertirTaux(parametreImpot);

        if (tauxPremiereTranche != 0.001m)
        {
            throw new InvalidOperationException(
                "Le taux configuré pour la première tranche doit être de 0,1 % en 2026.");
        }

        // ==========================================================
        // 9. Appliquer le barème progressif de l'article C53
        // ==========================================================

        const decimal seuilPremiereTranche = 500_000_000m;
        const decimal seuilDeuxiemeTranche = 1_000_000_000m;

        const decimal tauxDeuxiemeTranche = 0.002m;
        const decimal tauxTroisiemeTranche = 0.003m;

        decimal montantImpotPrincipal = 0m;

        // Première tranche : jusqu'à 500 millions.
        var basePremiereTranche = Math.Min(
            baseImposable,
            seuilPremiereTranche);

        montantImpotPrincipal +=
            basePremiereTranche * tauxPremiereTranche;

        // Deuxième tranche : fraction comprise entre 500 millions
        // et 1 milliard.
        if (baseImposable > seuilPremiereTranche)
        {
            var baseDeuxiemeTranche = Math.Min(
                baseImposable - seuilPremiereTranche,
                seuilDeuxiemeTranche - seuilPremiereTranche);

            montantImpotPrincipal +=
                baseDeuxiemeTranche * tauxDeuxiemeTranche;
        }

        // Troisième tranche : fraction supérieure à 1 milliard.
        if (baseImposable > seuilDeuxiemeTranche)
        {
            var baseTroisiemeTranche =
                baseImposable - seuilDeuxiemeTranche;

            montantImpotPrincipal +=
                baseTroisiemeTranche * tauxTroisiemeTranche;
        }

        montantImpotPrincipal = Math.Round(
            montantImpotPrincipal,
            2,
            MidpointRounding.AwayFromZero);

        var montantImpotTotal = montantImpotPrincipal;

        var tauxImpotApplique = Math.Round(
            montantImpotTotal / baseImposable,
            4,
            MidpointRounding.AwayFromZero);

        // ==========================================================
        // 10. Vérifier les acomptes
        // ==========================================================

        var acomptesVerses = declaration.AcomptesVerses ?? 0m;

        if (acomptesVerses < 0m)
        {
            throw new InvalidOperationException(
                "Les acomptes versés ne peuvent pas être négatifs.");
        }

        var soldeImpot = Math.Round(
            montantImpotTotal - acomptesVerses,
            2,
            MidpointRounding.AwayFromZero);

        // ==========================================================
        // 11. Préparer les résultats de la déclaration
        // ==========================================================

        declaration.ModeDeduction = null;
        declaration.OptionDeductionFiscaleId = null;

        declaration.TotalLoyersBruts = null;
        declaration.ChargesForfaitaires = null;
        declaration.ChargesReellesDeclarees = null;
        declaration.ChargesReellesAdmissibles = null;
        declaration.RevenuNetFoncier = null;

        declaration.BienImmobilierId = null;

        declaration.BaseImposable = baseImposable;

        declaration.TauxImpotApplique = tauxImpotApplique;
        declaration.MontantImpotPrincipal = montantImpotPrincipal;

        declaration.TauxCac = 0m;
        declaration.MontantCac = 0m;

        declaration.CodeRegleTauxCac = null;
        declaration.ReferenceLegaleTauxCac = null;

        declaration.CodeRegleTauxImpot =
            "TF_BAREME_PROGRESSIF_C53_2026";

        declaration.ReferenceLegaleTauxImpot =
            "Article C53 du CGI 2026 - barème progressif de la taxe foncière";

        declaration.MontantImpot = montantImpotTotal;
        declaration.AcomptesVerses = acomptesVerses;
        declaration.SoldeImpot = soldeImpot;

        declaration.DateCalcul = DateTime.UtcNow;

        // ==========================================================
        // 12. Enregistrer la photographie des biens retenus
        // ==========================================================

        await _repository.RemplacerBiensRetenusAsync(
            declaration.Id,
            biensRetenus,
            cancellationToken);

        // Enregistrer les modifications de la déclaration et
        // les nouvelles lignes dans le même SaveChanges.
        await _repository.EnregistrerAsync(cancellationToken);

        // ==========================================================
        // 13. Retourner le résultat
        // ==========================================================

        return new CalculFiscalResponse
        {
            Message =
                "Le calcul global de la propriété foncière a été effectué avec succès.",

            Id = declaration.Id,
            AnneeFiscale = declaration.AnneeFiscale,
            TypeImpot = declaration.TypeImpot,
            BienImmobilierId = null,

            BaseImposable = declaration.BaseImposable,

            MontantImpotPrincipal = declaration.MontantImpotPrincipal,
            TauxCac = declaration.TauxCac,
            MontantCac = declaration.MontantCac,

            MontantImpot = declaration.MontantImpot,
            AcomptesVerses = declaration.AcomptesVerses,
            SoldeImpot = declaration.SoldeImpot,

            DateCalcul = declaration.DateCalcul
        };
    }

    // ============================================================
    // 3. RÉCUPÉRER UN PARAMÈTRE FISCAL UNIQUE
    // ============================================================

    private static ParametreFiscal ObtenirParametreUnique(
        List<ParametreFiscal> parametres,
        string codeRegle,
        TypeImpotFiscal typeImpot)
    {
        var correspondances = parametres
            .Where(p => p.CodeRegle == codeRegle)
            .ToList();

        if (correspondances.Count == 0)
        {
            throw new InvalidOperationException(
                $"Le paramètre fiscal '{codeRegle}' est absent pour l'année demandée.");
        }

        if (correspondances.Count > 1)
        {
            throw new InvalidOperationException(
                $"Plusieurs paramètres fiscaux portent le code '{codeRegle}' pour l'année demandée.");
        }

        var parametre = correspondances[0];

        if (parametre.TypeParametre != TypeParametreFiscal.Taux)
        {
            throw new InvalidOperationException(
                $"Le paramètre '{codeRegle}' doit être de type Taux.");
        }

        if (parametre.TypeImpot != typeImpot)
        {
            throw new InvalidOperationException(
                $"Le paramètre '{codeRegle}' n'est pas associé au type d'impôt {typeImpot}.");
        }

        return parametre;
    }

    // ============================================================
    // 4. VALIDATION DES TAUX
    // ============================================================

    private static decimal ConvertirTaux(ParametreFiscal parametre)
    {
        // Convention de MarionGI :
        // 0.10 = 10 %, 0.15 = 15 %, 0.30 = 30 %.

        if (parametre.Valeur <= 0m || parametre.Valeur > 1m)
        {
            throw new InvalidOperationException(
                $"Le taux fiscal '{parametre.CodeRegle}' doit être supérieur à 0 et inférieur ou égal à 1. Valeur reçue : {parametre.Valeur}.");
        }

        return parametre.Valeur;
    }
}
