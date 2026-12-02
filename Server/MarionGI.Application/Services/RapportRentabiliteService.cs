using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Enums;

namespace MarionGI.Infrastructure.Services.Rapports;

public class RapportRentabiliteService : IRapportRentabiliteService
{
    private readonly IRapportRentabiliteRepository _repository;

    public RapportRentabiliteService(
        IRapportRentabiliteRepository repository)
    {
        _repository = repository;
    }

    public async Task<RapportRentabiliteDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "La société est obligatoire.",
                nameof(societeId));

        if (dateFin.Date < dateDebut.Date)
            throw new ArgumentException(
                "La date de fin doit être supérieure ou égale à la date de début.");

        var debut = dateDebut.Date;
        var finExclusive = dateFin.Date.AddDays(1);

        var rapport = new RapportRentabiliteDto
        {
            DateDebut = debut,
            DateFin = dateFin.Date
        };

        // 1. Récupération des biens de la société.
        var biens = await _repository.GetBiensBySocieteAsync(
            societeId,
            cancellationToken);

        if (biens.Count == 0)
            return rapport;

        var biensIds = biens
            .Select(b => b.Id)
            .ToList();

        // 2. Récupération des unités.
        var unites = await _repository.GetUnitesByBiensAsync(
            biensIds,
            cancellationToken);

        var unitesIds = unites
            .Select(u => u.Id)
            .ToList();

        // 3. Identification des unités occupées à la date de fin du rapport.
        var unitesOccupeesIds =
            await _repository.GetUnitesOccupeesALaDateAsync(
                unitesIds,
                dateFin.Date,
                cancellationToken);

        var unitesOccupees = unitesOccupeesIds.ToHashSet();

        // 4. Paiements confirmés.
        var paiements = await _repository.GetPaiementsConfirmesAsync(
            unitesIds,
            debut,
            finExclusive,
            cancellationToken);

        // 5. Dépenses des biens.
        var depenses = await _repository.GetChargesByBiensAsync(
            biensIds,
            cancellationToken);

        // 6. Construction des résultats par bien.
        var resultats = biens.ToDictionary(
            b => b.Id,
            b => new RentabiliteBienDto
            {
                BienImmobilierId = b.Id,
                Reference = b.Reference,
                Nom = b.Nom,
                Ville = b.Ville,
                Quartier = b.Quartier,
                ValeurAcquisition = b.ValeurAcquisition,
                ValeurEstimee = b.ValeurEstimee
            });

        // 7. Indicateurs d'occupation à la date de fin du rapport.
        foreach (var bien in biens)
        {
            var resultat = resultats[bien.Id];

            var unitesBien = unites
                .Where(u => u.BienImmobilierId == bien.Id)
                .ToList();

            resultat.NombreUnites = unitesBien.Count;

            // Unités disposant d'un contrat actif à la date de référence.
            resultat.NombreUnitesOccupees = unitesBien
                .Count(u => unitesOccupees.Contains(u.Id));

            // Unités disponibles à la date de référence.
            resultat.NombreUnitesDisponibles = unitesBien
                .Count(u =>
                    u.Statut == StatutDisponibilite.Disponible &&
                    !unitesOccupees.Contains(u.Id));

            // Unités en travaux à la date de référence.
            resultat.NombreUnitesEnTravaux = unitesBien
                .Count(u =>
                    u.Statut == StatutDisponibilite.EnTravaux);

            resultat.TauxOccupation = resultat.NombreUnites > 0
                ? Math.Round(
                    (decimal)resultat.NombreUnitesOccupees /
                    resultat.NombreUnites * 100m,
                    2)
                : 0m;
        }
        // 8. Ventilation des paiements confirmés.
        foreach (var paiement in paiements)
        {
            var bienId = paiement.Contrat
                .UniteLocative.BienImmobilierId;

            if (!resultats.TryGetValue(bienId, out var resultat))
                continue;

            switch (paiement.TypePaiement)
            {
                case TypePaiement.Loyer:
                    resultat.TotalLoyersEncaisse +=
                        paiement.MontantLoyerEncaisse
                        ?? paiement.Montant;
                    break;

                case TypePaiement.ChargesLocatives:
                    resultat.TotalChargesLocativesEncaisse +=
                        paiement.MontantChargesLocativesEncaisse
                        ?? paiement.Montant;
                    break;

                case TypePaiement.Caution:
                    resultat.TotalCautionsEncaisse +=
                        paiement.Montant;
                    break;

                case TypePaiement.Autre:
                    resultat.TotalAutresEncaissements +=
                        paiement.Montant;
                    break;
            }

            // Frais de transaction supportés par le propriétaire.
            resultat.TotalFraisTransaction +=
                paiement.FraisTransaction ?? 0m;
        }

        // 9. Calcul des dépenses engagées et payées.
        foreach (var depense in depenses)
        {
            if (!resultats.TryGetValue(
                depense.BienImmobilierId,
                out var resultat))
            {
                continue;
            }

            // Dépenses engagées pendant la période.
            if (depense.DateDepense >= debut &&
                depense.DateDepense < finExclusive)
            {
                resultat.TotalDepensesEngagees +=
                    depense.MontantTTC;
            }

            // Dépenses effectivement payées pendant la période.
            if (depense.DatePaiement.HasValue &&
                depense.DatePaiement.Value >= debut &&
                depense.DatePaiement.Value < finExclusive)
            {
                resultat.TotalDepensesPayees +=
                    depense.MontantTTC;
            }
        }

        // 10. Calcul des deux résultats opérationnels.
        foreach (var resultat in resultats.Values)
        {
            // Revenus réellement encaissés.
            // Les cautions sont volontairement exclues.
            var revenusExploitation =
                resultat.TotalLoyersEncaisse
                + resultat.TotalChargesLocativesEncaisse
                + resultat.TotalAutresEncaissements;

            // Résultat opérationnel de trésorerie :
            // revenus encaissés - dépenses payées - frais de transaction.
            resultat.ResultatOperationnelTresorerie =
                revenusExploitation
                - resultat.TotalDepensesPayees
                - resultat.TotalFraisTransaction;

            // Résultat opérationnel après dépenses engagées :
            // revenus encaissés - dépenses engagées - frais de transaction.
            resultat.ResultatOperationnelEngage =
                revenusExploitation
                - resultat.TotalDepensesEngagees
                - resultat.TotalFraisTransaction;

            // Compatibilité avec les anciennes utilisations
            // de ResultatNetOperationnel.
            resultat.ResultatNetOperationnel =
                resultat.ResultatOperationnelTresorerie;

            // Les rendements restent calculés sur le résultat
            // opérationnel de trésorerie.
            resultat.RendementSurAcquisition =
                CalculerRendement(
                    resultat.ResultatOperationnelTresorerie,
                    resultat.ValeurAcquisition);

            resultat.RendementSurValeurEstimee =
                CalculerRendement(
                    resultat.ResultatOperationnelTresorerie,
                    resultat.ValeurEstimee);
        }

        // 11. Ventilation des charges.
        foreach (var resultat in resultats.Values)
        {
            resultat.VentilationCharges = depenses
                .Where(d =>
                    d.BienImmobilierId == resultat.BienImmobilierId &&
                    d.DateDepense >= debut &&
                    d.DateDepense < finExclusive)
                .GroupBy(d => d.TypeCharge)
                .Select(g => new VentilationChargeRentabiliteDto
                {
                    TypeCharge = g.Key,

                    MontantEngage = g.Sum(d => d.MontantTTC),

                    MontantPaye = g
                        .Where(d =>
                            d.DatePaiement.HasValue &&
                            d.DatePaiement.Value >= debut &&
                            d.DatePaiement.Value < finExclusive)
                        .Sum(d => d.MontantTTC),

                    NombreDepenses = g.Count()
                })
                .OrderByDescending(c => c.MontantEngage)
                .ToList();
        }

        rapport.Biens = resultats.Values
            .OrderBy(b => b.Nom)
            .ToList();

        // 12. Synthèse globale.
        var synthese = rapport.Synthese;

        synthese.NombreBiens = rapport.Biens.Count;

        synthese.TotalLoyersEncaisse =
            rapport.Biens.Sum(b => b.TotalLoyersEncaisse);

        synthese.TotalChargesLocativesEncaisse =
            rapport.Biens.Sum(b => b.TotalChargesLocativesEncaisse);

        synthese.TotalCautionsEncaisse =
            rapport.Biens.Sum(b => b.TotalCautionsEncaisse);

        synthese.TotalAutresEncaissements =
            rapport.Biens.Sum(b => b.TotalAutresEncaissements);

        synthese.TotalDepensesEngagees =
            rapport.Biens.Sum(b => b.TotalDepensesEngagees);

        synthese.TotalDepensesPayees =
            rapport.Biens.Sum(b => b.TotalDepensesPayees);

        synthese.TotalFraisTransaction =
            rapport.Biens.Sum(b => b.TotalFraisTransaction);

        // Résultat opérationnel de trésorerie global.
        synthese.ResultatOperationnelTresorerie =
            rapport.Biens.Sum(b => b.ResultatOperationnelTresorerie);

        // Résultat opérationnel après dépenses engagées global.
        synthese.ResultatOperationnelEngage =
            rapport.Biens.Sum(b => b.ResultatOperationnelEngage);

        // Compatibilité avec les anciennes utilisations.
        synthese.ResultatNetOperationnel =
            synthese.ResultatOperationnelTresorerie;

        synthese.NombreUnites =
            rapport.Biens.Sum(b => b.NombreUnites);

        synthese.NombreUnitesOccupees =
            rapport.Biens.Sum(b => b.NombreUnitesOccupees);

        synthese.NombreUnitesDisponibles =
            rapport.Biens.Sum(b => b.NombreUnitesDisponibles);

        synthese.NombreUnitesEnTravaux =
            rapport.Biens.Sum(b => b.NombreUnitesEnTravaux);

        synthese.TauxOccupation = synthese.NombreUnites > 0
            ? Math.Round(
                (decimal)synthese.NombreUnitesOccupees /
                synthese.NombreUnites * 100m,
                2)
            : 0m;

        return rapport;
    }

    private static decimal? CalculerRendement(
        decimal resultatNet,
        decimal? valeur)
    {
        if (!valeur.HasValue || valeur.Value <= 0m)
            return null;

        return Math.Round(
            resultatNet / valeur.Value * 100m,
            2);
    }
}
