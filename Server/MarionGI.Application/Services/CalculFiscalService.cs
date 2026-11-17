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
                (c.StatutDeductibilite !=
                    StatutDeductibilite.Deductible &&
                 c.StatutDeductibilite !=
                    StatutDeductibilite.PartiellementDeductible)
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
                c.MontantTTC < 0m);

            if (chargeInvalide)
            {
                throw new InvalidOperationException(
                    "Une ou plusieurs charges présentent un statut ou un montant fiscalement admissible invalide.");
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

        declaration.MontantImpotPrincipal = montantImpotPrincipal;
        declaration.TauxCac = tauxCac;
        declaration.MontantCac = montantCac;

        declaration.MontantImpot = montantImpotTotal;

        declaration.AcomptesVerses = acomptesVerses;
        declaration.SoldeImpot = soldeImpot;

        declaration.DateCalcul = DateTime.UtcNow;

        await _repository.EnregistrerAsync(cancellationToken);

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
        // 1. Vérifier que la déclaration concerne un bien précis.

        if (!declaration.BienImmobilierId.HasValue)
        {
            throw new InvalidOperationException(
                "Une déclaration de propriété foncière doit être associée à un bien immobilier.");
        }

        var bienImmobilierId = declaration.BienImmobilierId.Value;

        // 2. Vérifier que le bien appartient à la société.

        var bienExiste = await _repository.BienExisteAsync(
            bienImmobilierId,
            societeId,
            cancellationToken);

        if (!bienExiste)
        {
            throw new InvalidOperationException(
                "Le bien immobilier est introuvable ou n'appartient pas à cette société.");
        }

        // 3. Récupérer la valeur fiscale officielle.

        var valeurOfficielle =
            await _repository.ObtenirValeurFiscaleOfficielleAsync(
                bienImmobilierId,
                societeId,
                declaration.AnneeFiscale,
                cancellationToken);

        if (valeurOfficielle == null)
        {
            throw new InvalidOperationException(
                $"Aucune valeur fiscale officielle n'est enregistrée pour ce bien en {declaration.AnneeFiscale}.");
        }

        if (valeurOfficielle.Montant <= 0m)
        {
            throw new InvalidOperationException(
                "La valeur fiscale officielle doit être supérieure à zéro.");
        }

        // 4. Récupérer le taux de la propriété foncière.
        //
        // Le paramètre est générique : RegimeFiscalId = NULL.
        // Le dépôt doit donc retourner les paramètres génériques
        // lorsque le code du régime est une chaîne vide.

        var parametres = await _repository.ObtenirParametresFiscauxAsync(
            string.Empty,
            TypeImpotFiscal.ProprieteFonciere,
            declaration.AnneeFiscale,
            cancellationToken);

        if (parametres == null || parametres.Count == 0)
        {
            throw new InvalidOperationException(
                $"Aucun paramètre fiscal n'est configuré pour la propriété foncière de l'année {declaration.AnneeFiscale}.");
        }

        var parametreImpot = ObtenirParametreUnique(
            parametres,
            CodeTauxImpotPropriete,
            TypeImpotFiscal.ProprieteFonciere);

        var tauxImpot = ConvertirTaux(parametreImpot);

        // 5. Déterminer la base imposable.

        var baseImposable = valeurOfficielle.Montant;

        // 6. Calculer uniquement l'impôt principal.
        // Aucun CAC n'est appliqué à ce calcul.

        var montantImpotPrincipal = Math.Round(
            baseImposable * tauxImpot,
            2,
            MidpointRounding.AwayFromZero);

        var montantImpotTotal = montantImpotPrincipal;

        // 7. Vérifier les acomptes.

        var acomptesVerses = declaration.AcomptesVerses ?? 0m;

        if (acomptesVerses < 0m)
        {
            throw new InvalidOperationException(
                "Le montant des acomptes déjà versés ne peut pas être négatif.");
        }

        var soldeImpot = Math.Round(
            montantImpotTotal - acomptesVerses,
            2,
            MidpointRounding.AwayFromZero);

        // 8. Enregistrer les résultats.

        declaration.ModeDeduction = null;
        declaration.OptionDeductionFiscaleId = null;

        declaration.TotalLoyersBruts = null;
        declaration.ChargesForfaitaires = null;
        declaration.ChargesReellesDeclarees = null;
        declaration.ChargesReellesAdmissibles = null;
        declaration.RevenuNetFoncier = null;

        declaration.BaseImposable = baseImposable;

        declaration.MontantImpotPrincipal = montantImpotPrincipal;

        // Aucun CAC pour la propriété foncière.
        declaration.TauxCac = 0m;
        declaration.MontantCac = 0m;

        declaration.MontantImpot = montantImpotTotal;
        declaration.AcomptesVerses = acomptesVerses;
        declaration.SoldeImpot = soldeImpot;

        declaration.DateCalcul = DateTime.UtcNow;

        await _repository.EnregistrerAsync(cancellationToken);

        return new CalculFiscalResponse
        {
            Message = "Le calcul de la propriété foncière a été effectué avec succès.",

            Id = declaration.Id,
            AnneeFiscale = declaration.AnneeFiscale,
            TypeImpot = declaration.TypeImpot,
            BienImmobilierId = declaration.BienImmobilierId,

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
