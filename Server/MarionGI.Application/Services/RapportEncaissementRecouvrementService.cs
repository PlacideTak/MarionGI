using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using System.Globalization;

namespace MarionGI.Application.Services.Rapports;

public class RapportEncaissementRecouvrementService
    : IRapportEncaissementRecouvrementService
{
    private readonly IRapportEncaissementRecouvrementRepository _repository;

    public RapportEncaissementRecouvrementService(
        IRapportEncaissementRecouvrementRepository repository)
    {
        _repository = repository;
    }

    public async Task<RapportEncaissementRecouvrementDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "La société est obligatoire.",
                nameof(societeId));

        if (dateDebut.Date > dateFin.Date)
            throw new ArgumentException(
                "La date de début doit être antérieure ou égale à la date de fin.");

        var dateReference = DateTime.Today;

        // Le rapport travaille sur des mois calendaires complets.
        var premierMois = new DateTime(
            dateDebut.Year,
            dateDebut.Month,
            1);

        var dernierMois = new DateTime(
            dateFin.Year,
            dateFin.Month,
            1);

        var finExclusive = dernierMois.AddMonths(1);

        // 1. Récupération des contrats concernés.
        var contrats = await _repository.ObtenirContratsAsync(
            societeId,
            premierMois,
            finExclusive,
            cancellationToken);

        var rapport = new RapportEncaissementRecouvrementDto
        {
            DateDebut = dateDebut.Date,
            DateFin = dateFin.Date,
            DateGeneration = DateTime.Now
        };

        if (contrats.Count == 0)
            return rapport;

        // 2. Récupération des paiements confirmés.
        var contratIds = contrats
            .Select(c => c.Id)
            .Distinct()
            .ToList();

        var paiements = await _repository.ObtenirPaiementsConfirmesAsync(
            contratIds,
            premierMois,
            finExclusive,
            cancellationToken);

        // 3. Regroupement des paiements par contrat et par mois.
        var paiementsParEcheance = paiements
            .Where(p => p.MoisLoyer.HasValue)
            .GroupBy(p => new
            {
                p.ContratId,
                Annee = p.MoisLoyer!.Value.Year,
                Mois = p.MoisLoyer.Value.Month
            })
            .ToDictionary(
                g => (g.Key.ContratId, g.Key.Annee, g.Key.Mois),
                g => new
                {
                    Loyer = g
                        .Where(p => p.TypePaiement == TypePaiement.Loyer)
                        .Sum(p => p.MontantLoyerEncaisse
                            ?? p.Montant),

                    Charges = g
                        .Where(p => p.TypePaiement == TypePaiement.ChargesLocatives)
                        .Sum(p => p.MontantChargesLocativesEncaisse
                            ?? p.Montant)
                });

        // 4. Construction des échéances mensuelles.
        foreach (var contrat in contrats)
        {
            var dateFinEffective = contrat.DateResiliation.HasValue
                ? Min(contrat.DateFin, contrat.DateResiliation.Value)
                : contrat.DateFin;

            if (dateFinEffective.Date < premierMois.Date ||
                contrat.DateDebut.Date >= finExclusive.Date)
            {
                continue;
            }

            var moisDebutContrat = new DateTime(
                contrat.DateDebut.Year,
                contrat.DateDebut.Month,
                1);

            var moisFinContrat = new DateTime(
                dateFinEffective.Year,
                dateFinEffective.Month,
                1);

            var moisCourant = moisDebutContrat > premierMois
                ? moisDebutContrat
                : premierMois;

            var moisFin = moisFinContrat < dernierMois
                ? moisFinContrat
                : dernierMois;

            while (moisCourant <= moisFin)
            {
                var cle = (
                    contrat.Id,
                    moisCourant.Year,
                    moisCourant.Month);

                paiementsParEcheance.TryGetValue(
                    cle,
                    out var paiementMois);

                var loyerEncaisse = paiementMois?.Loyer ?? 0m;
                var chargesEncaissees = paiementMois?.Charges ?? 0m;

                // Les montants du contrat sont mensuels.
                // La fréquence de paiement n'intervient pas dans le calcul.
                var loyerExigible = contrat.MontantLoyer;
                var chargesExigibles =
                    contrat.MontantChargesLocatives ?? 0m;

                var totalExigible =
                    loyerExigible + chargesExigibles;

                var totalEncaisse =
                    loyerEncaisse + chargesEncaissees;

                var resteARecouvrer = Math.Max(
                    0m,
                    totalExigible - totalEncaisse);

                var dateExigibilite = moisCourant.AddDays(
                    contrat.DelaiJoursTolerance);

                var estEnRetard =
                    resteARecouvrer > 0m &&
                    dateReference.Date > dateExigibilite.Date;

                var joursRetard = estEnRetard
                    ? (dateReference.Date - dateExigibilite.Date).Days
                    : 0;

                var statut = DeterminerStatut(
                    totalEncaisse,
                    resteARecouvrer,
                    dateExigibilite,
                    dateReference);

                var dateFinPeriode = Min(
                    moisCourant.AddMonths(1).AddDays(-1),
                    dateFinEffective.Date);

                rapport.Echeances.Add(new EcheanceRecouvrementDto
                {
                    ContratId = contrat.Id,
                    ReferenceContrat = contrat.Reference,

                    LocataireId = contrat.LocataireId,
                    NomLocataire =
                        $"{contrat.Locataire.Prenom} {contrat.Locataire.Nom}".Trim(),

                    BienImmobilierId =
                        contrat.UniteLocative.BienImmobilierId,

                    NomBien =
                        contrat.UniteLocative.BienImmobilier.Nom,

                    UniteLocativeId = contrat.UniteLocativeId,
                    ReferenceUnite = contrat.UniteLocative.Reference,

                    DateDebutPeriode = moisCourant,
                    DateFinPeriode = dateFinPeriode,
                    DateExigibilite = dateExigibilite,

                    LoyerExigible = loyerExigible,
                    ChargesExigibles = chargesExigibles,
                    TotalExigible = totalExigible,

                    LoyerEncaisse = loyerEncaisse,
                    ChargesEncaissees = chargesEncaissees,
                    TotalEncaisse = totalEncaisse,

                    ResteARecouvrer = resteARecouvrer,
                    EstEnRetard = estEnRetard,
                    JoursRetard = joursRetard,
                    Statut = statut
                });

                moisCourant = moisCourant.AddMonths(1);
            }
        }

        // 5. Synthèse générale.
        CalculerSynthese(rapport);

        // 6. Regroupement par bien immobilier.
        CalculerRecouvrementParBien(rapport, contrats);

        // 7. Évolution mensuelle.
        CalculerEvolutionMensuelle(rapport);

        // Tri chronologique des échéances.
        rapport.Echeances = rapport.Echeances
            .OrderBy(e => e.DateDebutPeriode)
            .ThenBy(e => e.NomBien)
            .ThenBy(e => e.NomLocataire)
            .ToList();

        return rapport;
    }

    private static void CalculerSynthese(
        RapportEncaissementRecouvrementDto rapport)
    {
        var echeances = rapport.Echeances;
        var synthese = rapport.Synthese;

        synthese.NombreEcheances = echeances.Count;

        synthese.NombreEcheancesReglees = echeances.Count(
            e => e.Statut == StatutEcheanceRecouvrement.Reglee);

        synthese.NombreEcheancesPartiellementReglees = echeances.Count(
            e => e.Statut == StatutEcheanceRecouvrement.PartiellementReglee);

        synthese.NombreEcheancesImpayees = echeances.Count(
            e => e.Statut == StatutEcheanceRecouvrement.Impayee);

        synthese.TotalLoyersExigibles =
            echeances.Sum(e => e.LoyerExigible);

        synthese.TotalChargesExigibles =
            echeances.Sum(e => e.ChargesExigibles);

        synthese.TotalExigible =
            synthese.TotalLoyersExigibles +
            synthese.TotalChargesExigibles;

        synthese.TotalLoyersEncaisses =
            echeances.Sum(e => e.LoyerEncaisse);

        synthese.TotalChargesEncaissees =
            echeances.Sum(e => e.ChargesEncaissees);

        synthese.TotalEncaisse =
            synthese.TotalLoyersEncaisses +
            synthese.TotalChargesEncaissees;

        synthese.TotalResteARecouvrer =
            echeances.Sum(e => e.ResteARecouvrer);

        synthese.TauxRecouvrement =
            synthese.TotalExigible > 0m
                ? Math.Round(
                    synthese.TotalEncaisse / synthese.TotalExigible * 100m,
                    2)
                : 0m;

        var echeancesEnRetard = echeances
            .Where(e => e.EstEnRetard)
            .ToList();

        synthese.NombreEcheancesEnRetard =
            echeancesEnRetard.Count;

        synthese.TotalEnRetard =
            echeancesEnRetard.Sum(e => e.ResteARecouvrer);
    }

    private static void CalculerRecouvrementParBien(
        RapportEncaissementRecouvrementDto rapport,
        List<Contrat> contrats)
    {
        var informationsBiens = contrats
            .GroupBy(c => c.UniteLocative.BienImmobilierId)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Reference = g.First().UniteLocative.BienImmobilier.Reference,
                    Nom = g.First().UniteLocative.BienImmobilier.Nom
                });

        rapport.Biens = rapport.Echeances
            .GroupBy(e => e.BienImmobilierId)
            .Select(g =>
            {
                var totalExigible = g.Sum(e => e.TotalExigible);
                var totalEncaisse = g.Sum(e => e.TotalEncaisse);

                var info = informationsBiens[g.Key];

                return new RecouvrementBienDto
                {
                    BienImmobilierId = g.Key,
                    ReferenceBien = info.Reference,
                    NomBien = info.Nom,

                    NombreEcheances = g.Count(),

                    TotalExigible = totalExigible,
                    TotalEncaisse = totalEncaisse,

                    ResteARecouvrer = g.Sum(
                        e => e.ResteARecouvrer),

                    TauxRecouvrement = totalExigible > 0m
                        ? Math.Round(
                            totalEncaisse / totalExigible * 100m,
                            2)
                        : 0m,

                    NombreEcheancesEnRetard =
                        g.Count(e => e.EstEnRetard)
                };
            })
            .OrderBy(b => b.NomBien)
            .ToList();
    }

    private static void CalculerEvolutionMensuelle(
        RapportEncaissementRecouvrementDto rapport)
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");

        rapport.EvolutionMensuelle = rapport.Echeances
            .GroupBy(e => new
            {
                e.DateDebutPeriode.Year,
                e.DateDebutPeriode.Month
            })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g =>
            {
                var totalExigible = g.Sum(e => e.TotalExigible);
                var totalEncaisse = g.Sum(e => e.TotalEncaisse);

                var date = new DateTime(
                    g.Key.Year,
                    g.Key.Month,
                    1);

                return new EvolutionRecouvrementMensuelDto
                {
                    Annee = g.Key.Year,
                    Mois = g.Key.Month,

                    Libelle = date.ToString(
                        "MMMM yyyy",
                        culture),

                    TotalExigible = totalExigible,
                    TotalEncaisse = totalEncaisse,

                    ResteARecouvrer = g.Sum(
                        e => e.ResteARecouvrer),

                    TauxRecouvrement = totalExigible > 0m
                        ? Math.Round(
                            totalEncaisse / totalExigible * 100m,
                            2)
                        : 0m
                };
            })
            .ToList();
    }

    private static StatutEcheanceRecouvrement DeterminerStatut(
        decimal totalEncaisse,
        decimal resteARecouvrer,
        DateTime dateExigibilite,
        DateTime dateReference)
    {
        if (resteARecouvrer <= 0m)
            return StatutEcheanceRecouvrement.Reglee;

        // Une échéance non encore exigible n'est pas impayée.
        if (dateReference.Date <= dateExigibilite.Date)
            return StatutEcheanceRecouvrement.AVenir;

        if (totalEncaisse > 0m)
            return StatutEcheanceRecouvrement.PartiellementReglee;

        return StatutEcheanceRecouvrement.Impayee;
    }

    private static DateTime Min(DateTime a, DateTime b)
        => a <= b ? a : b;
}
