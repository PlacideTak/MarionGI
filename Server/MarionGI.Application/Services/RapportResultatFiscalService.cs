using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

public class RapportResultatFiscalService : IRapportResultatFiscalService
{
    private const string CodeRegimeFiscal = "IRPP_FONCIER";
    private const string CodeTauxImpot = "RF_TAUX_LIBERATOIRE";
    private const string CodeTauxCac = "RF_CAC";
    private const string CodeTauxImpotPropriete = "TF_TAUX_PROPRIETE";

    private readonly IRapportResultatFiscalRepository _repository;

    public RapportResultatFiscalService(
        IRapportResultatFiscalRepository repository)
    {
        _repository = repository
            ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<RapportResultatFiscalDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. VALIDATION DES PARAMÈTRES
        // ============================================================

        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "La société est obligatoire.");

        if (dateDebut == default || dateFin == default)
            throw new ArgumentException(
                "Les dates de début et de fin sont obligatoires.");

        if (dateDebut.Date > dateFin.Date)
            throw new ArgumentException(
                "La date de début doit être antérieure ou égale à la date de fin.");

        // Un rapport fiscal doit couvrir un seul exercice.
        if (dateDebut.Year != dateFin.Year)
            throw new ArgumentException(
                "Le rapport fiscal doit couvrir un seul exercice fiscal.");

        var debut = dateDebut.Date;
        var finExclusive = dateFin.Date.AddDays(1);

        // ============================================================
        // 2. RÉCUPÉRATION DES DONNÉES
        // ============================================================

        var nomSociete = await _repository.ObtenirNomSocieteAsync(
            societeId,
            cancellationToken);

        var totalLoyers = await _repository.ObtenirTotalLoyersEncaissesAsync(
            societeId,
            dateDebut,
            dateFin,
            cancellationToken);

        var chargesReelles = await _repository.ObtenirChargesReellesPayeesAsync(
            societeId,
            dateDebut,
            dateFin,
            cancellationToken);

        var chargesAdmissibles =
            await _repository.ObtenirChargesAdmissiblesAsync(
                societeId,
                dateDebut,
                dateFin,
                cancellationToken);

        var declarations =
            await _repository.ObtenirDeclarationsFiscalesAsync(
                societeId,
                dateDebut,
                dateFin,
                cancellationToken);

        var reglements =
            await _repository.ObtenirReglementsFiscalAsync(
                societeId,
                dateDebut,
                dateFin,
                cancellationToken);

        var valeursFiscales =
            await _repository.ObtenirValeursFiscalesBiensAsync(
                societeId,
                dateDebut,
                dateFin,
                cancellationToken);

        var parametres =
            await _repository.ObtenirParametresFiscauxAsync(
                CodeRegimeFiscal,
                dateDebut,
                dateFin,
                cancellationToken);

        if (totalLoyers < 0m)
            throw new InvalidOperationException(
                "Le total des loyers encaissés ne peut pas être négatif.");

        // ============================================================
        // 3. PARAMÈTRES FISCAUX
        // ============================================================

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

        // ============================================================
        // 4. CHARGES RÉELLES EFFECTIVEMENT PAYÉES
        // ============================================================

        var paiementsCharges = chargesReelles
            .SelectMany(c => c.Paiements
                .Where(p =>
                    !p.EstSupprime &&
                    p.DatePaiement >= debut &&
                    p.DatePaiement < finExclusive))
            .ToList();

        if (paiementsCharges.Any(p => p.MontantPaye <= 0m))
        {
            throw new InvalidOperationException(
                "Un paiement de charge présente un montant nul ou négatif.");
        }

        var totalChargesReelles = paiementsCharges
            .Sum(p => p.MontantPaye);

        // ============================================================
        // 5. CHARGES FISCALEMENT ADMISSIBLES
        // ============================================================

        if (chargesAdmissibles.Any(c =>
            c.MontantTTC < 0m ||
            c.MontantRetenu < 0m ||
            c.MontantRetenu > c.MontantTTC))
        {
            throw new InvalidOperationException(
                "Une charge fiscalement admissible présente des montants incohérents.");
        }

        var chargesReellesDeclarees =
            chargesAdmissibles.Sum(c => c.MontantTTC);

        var chargesReellesAdmissibles =
            chargesAdmissibles.Sum(c => c.MontantRetenu);

        // ============================================================
        // 6. IMPÔT SUR LA PROPRIÉTÉ FONCIÈRE
        // ============================================================

        var declarationsPropriete = declarations
            .Where(d =>
                !d.EstSupprime &&
                d.TypeImpot == TypeImpotFiscal.ProprieteFonciere)
            .ToList();

        decimal impotPropriete;

        if (declarationsPropriete.Count > 0)
        {
            impotPropriete = declarationsPropriete
                .Sum(d => d.MontantImpot);
        }
        else
        {
            var valeursOfficielles = valeursFiscales
                .Where(v =>
                    v.TypeValeur == TypeValeurFiscale.Officielle)
                .ToList();

            if (valeursOfficielles.Count > 0)
            {
                var parametrePropriete = ObtenirParametreUnique(
                    parametres,
                    CodeTauxImpotPropriete,
                    TypeImpotFiscal.ProprieteFonciere);

                var tauxPropriete = ConvertirTaux(parametrePropriete);

                var valeurTotale = valeursOfficielles
                    .Sum(v => v.Montant);

                impotPropriete = Arrondir(
                    valeurTotale * tauxPropriete);
            }
            else
            {
                impotPropriete = 0m;
            }
        }

        // ============================================================
        // 7. AUTRES IMPÔTS DÉCLARÉS
        // ============================================================

        var autresImpots = declarations
            .Where(d =>
                !d.EstSupprime &&
                d.TypeImpot != TypeImpotFiscal.RevenusFonciers &&
                d.TypeImpot != TypeImpotFiscal.ProprieteFonciere)
            .Sum(d => d.MontantImpot);

        // ============================================================
        // 8. CONSTRUCTION DES DEUX SCÉNARIOS
        // ============================================================

        var scenarioForfait = CalculerScenario(
            ModeDeductionCharges.Forfait30Pourcent,
            totalLoyers,
            chargesReellesDeclarees,
            chargesReellesAdmissibles,
            totalChargesReelles,
            tauxImpot,
            tauxCac,
            impotPropriete,
            autresImpots);

        var scenarioFraisReels = CalculerScenario(
            ModeDeductionCharges.FraisReels,
            totalLoyers,
            chargesReellesDeclarees,
            chargesReellesAdmissibles,
            totalChargesReelles,
            tauxImpot,
            tauxCac,
            impotPropriete,
            autresImpots);

        // ============================================================
        // 9. MODE DE DÉDUCTION OFFICIEL
        // ============================================================

        var declarationRevenus = declarations
            .Where(d =>
                !d.EstSupprime &&
                d.TypeImpot == TypeImpotFiscal.RevenusFonciers &&
                d.AnneeFiscale == dateDebut.Year)
            .OrderByDescending(d => d.DateCalcul)
            .FirstOrDefault();

        var modeOfficiel = declarationRevenus?.ModeDeduction;

        ModeDeductionCharges? modeAvantageux = null;

        if (scenarioForfait.TotalFiscalite <
            scenarioFraisReels.TotalFiscalite)
        {
            modeAvantageux =
                ModeDeductionCharges.Forfait30Pourcent;
        }
        else if (scenarioFraisReels.TotalFiscalite <
                 scenarioForfait.TotalFiscalite)
        {
            modeAvantageux =
                ModeDeductionCharges.FraisReels;
        }

        // ============================================================
        // 10. IMPÔTS EXIGIBLES, PAYÉS ET RESTANT DUS
        // ============================================================


        // ============================================================
        // 10. IMPÔTS EXIGIBLES, PAYÉS ET RESTANT DUS
        // ============================================================

        var declarationsActives = declarations
            .Where(d => !d.EstSupprime)
            .ToList();

        if (declarationsActives.Any(d => d.MontantImpot < 0m))
        {
            throw new InvalidOperationException(
                "Une déclaration fiscale présente un montant négatif.");
        }

        // Tous les règlements des déclarations concernées.
        var tousLesReglements = declarationsActives
            .SelectMany(d => d.Reglements)
            .Where(r => !r.EstSupprime)
            .ToList();

        // Validation des règlements confirmés.
        if (tousLesReglements.Any(r =>
            r.Statut == StatutReglementFiscal.Confirme &&
            r.Montant <= 0m))
        {
            throw new InvalidOperationException(
                "Un règlement fiscal confirmé présente un montant nul ou négatif.");
        }

        // Total des impôts exigibles.
        var totalImpotsExigibles = declarationsActives
            .Sum(d => d.MontantImpot);

        // Total des règlements confirmés pendant la période.
        var totalImpotsPayes = tousLesReglements
            .Where(r =>
                r.Statut == StatutReglementFiscal.Confirme &&
                r.DatePaiement >= debut &&
                r.DatePaiement < finExclusive)
            .Sum(r => r.Montant);

        // Solde restant dû, calculé déclaration par déclaration.
        var totalImpotsRestantDus = declarationsActives
            .Sum(d =>
            {
                var montantPaye = d.Reglements
                    .Where(r =>
                        !r.EstSupprime &&
                        r.Statut == StatutReglementFiscal.Confirme)
                    .Sum(r => r.Montant);

                return Math.Max(
                    0m,
                    d.MontantImpot - montantPaye);
            });

        // ============================================================
        // 11. RÉSULTAT IMMOBILIER
        // ============================================================

        var resultatAvantFiscalite =
            totalLoyers - totalChargesReelles;

        var scenarioOfficiel = modeOfficiel switch
        {
            ModeDeductionCharges.Forfait30Pourcent =>
                scenarioForfait,

            ModeDeductionCharges.FraisReels =>
                scenarioFraisReels,

            _ => null
        };

        var resultatApresFiscalite =
            scenarioOfficiel?.ResultatApresFiscalite
            ?? scenarioForfait.ResultatApresFiscalite;

        // ============================================================
        // 12. DTO FINAL
        // ============================================================

        return new RapportResultatFiscalDto
        {
            DateDebut = dateDebut,
            DateFin = dateFin,
            SocieteId = societeId,

            NomProprietaire = nomSociete,

            TotalLoyersEncaisses = Arrondir(totalLoyers),
            TotalChargesReelles = Arrondir(totalChargesReelles),

            ResultatAvantFiscalite =
                Arrondir(resultatAvantFiscalite),

            ResultatApresFiscalite =
                Arrondir(resultatApresFiscalite),

            TotalImpotProprieteFonciere =
                Arrondir(impotPropriete),

            TotalAutresImpots =
                Arrondir(autresImpots),

            ScenarioForfait30 = scenarioForfait,
            ScenarioFraisReels = scenarioFraisReels,

            ModeDeductionOfficiel = modeOfficiel,
            ModeDeductionLePlusAvantageux = modeAvantageux,

            EcartImpotEntreScenarios = Arrondir(Math.Abs(
                scenarioForfait.TotalFiscalite -
                scenarioFraisReels.TotalFiscalite)),

            TotalImpotsExigibles =
                Arrondir(totalImpotsExigibles),

            TotalImpotsPayes =
                Arrondir(totalImpotsPayes),

            TotalImpotsRestantDus =
                Arrondir(totalImpotsRestantDus),

            DateGeneration = DateTime.UtcNow
        };
    }

    // ============================================================
    // CALCUL D'UN SCÉNARIO FISCAL
    // ============================================================

    private static ScenarioFiscalDto CalculerScenario(
        ModeDeductionCharges mode,
        decimal loyers,
        decimal chargesDeclarees,
        decimal chargesAdmissibles,
        decimal chargesReellesPayees,
        decimal tauxImpot,
        decimal tauxCac,
        decimal impotPropriete,
        decimal autresImpots)
    {
        var chargesForfaitaires = 0m;
        var chargesDeductibles = 0m;

        if (mode == ModeDeductionCharges.Forfait30Pourcent)
        {
            chargesForfaitaires = Arrondir(loyers * 0.30m);
            chargesDeductibles = chargesForfaitaires;
        }
        else
        {
            chargesDeductibles = chargesAdmissibles;
        }

        var revenuNet = Math.Max(
            0m,
            loyers - chargesDeductibles);

        var baseImposable = revenuNet;

        var impotPrincipal = Arrondir(
            baseImposable * tauxImpot);

        var montantCac = Arrondir(
            impotPrincipal * tauxCac);

        var impotRevenusFonciers = Arrondir(
            impotPrincipal + montantCac);

        var totalFiscalite = Arrondir(
            impotRevenusFonciers +
            impotPropriete +
            autresImpots);

        // Résultat de trésorerie :
        // loyers encaissés - dépenses payées - fiscalité calculée.
        var resultatApresFiscalite = Arrondir(
            loyers -
            chargesReellesPayees -
            totalFiscalite);

        var tauxEffectif = loyers > 0m
            ? Arrondir(totalFiscalite / loyers * 100m)
            : 0m;

        return new ScenarioFiscalDto
        {
            ModeDeduction = mode,

            TotalLoyersBruts = Arrondir(loyers),

            ChargesReellesDeclarees =
                Arrondir(chargesDeclarees),

            ChargesReellesAdmissibles =
                Arrondir(chargesAdmissibles),

            ChargesForfaitaires =
                Arrondir(chargesForfaitaires),

            ChargesDeductibles =
                Arrondir(chargesDeductibles),

            RevenuNetFoncier =
                Arrondir(revenuNet),

            BaseImposable =
                Arrondir(baseImposable),

            MontantImpotPrincipal =
                impotPrincipal,

            TauxCac = tauxCac,
            MontantCac = montantCac,

            MontantImpotRevenusFonciers =
                impotRevenusFonciers,

            MontantImpotProprieteFonciere =
                Arrondir(impotPropriete),

            MontantAutresImpots =
                Arrondir(autresImpots),

            TotalFiscalite = totalFiscalite,

            ResultatApresFiscalite =
                resultatApresFiscalite,

            TauxEffectifFiscalite = tauxEffectif
        };
    }

    // ============================================================
    // VALIDATION DES PARAMÈTRES
    // ============================================================

    private static ParametreFiscal ObtenirParametreUnique(
        List<ParametreFiscal> parametres,
        string codeRegle,
        TypeImpotFiscal typeImpot)
    {
        var correspondances = parametres
            .Where(p =>
                p.CodeRegle == codeRegle &&
                p.TypeImpot == typeImpot)
            .ToList();

        if (correspondances.Count == 0)
        {
            throw new InvalidOperationException(
                $"Le paramètre fiscal '{codeRegle}' est introuvable pour {typeImpot}.");
        }

        if (correspondances.Count > 1)
        {
            throw new InvalidOperationException(
                $"Plusieurs paramètres fiscaux portent le code '{codeRegle}'.");
        }

        var parametre = correspondances[0];

        if (parametre.TypeParametre != TypeParametreFiscal.Taux)
        {
            throw new InvalidOperationException(
                $"Le paramètre '{codeRegle}' doit être de type Taux.");
        }

        return parametre;
    }

    private static decimal ConvertirTaux(ParametreFiscal parametre)
    {
        if (parametre.Valeur < 0m || parametre.Valeur > 1m)
        {
            throw new InvalidOperationException(
                $"Le taux '{parametre.CodeRegle}' doit être compris entre 0 et 1.");
        }

        return parametre.Valeur;
    }

    private static decimal Arrondir(decimal montant)
    {
        return Math.Round(
            montant,
            2,
            MidpointRounding.AwayFromZero);
    }
}
