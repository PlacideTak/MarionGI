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
        var fin = dateFin.Date;
        var finExclusive = fin.AddDays(1);

        var rapport = new RapportRentabiliteDto
        {
            DateDebut = debut,
            DateFin = fin
        };

        // ========================================================
        // 1. RÉCUPÉRATION DES BIENS DE LA SOCIÉTÉ
        // ========================================================

        var biens = await _repository.GetBiensBySocieteAsync(
            societeId,
            cancellationToken);

        if (biens.Count == 0)
            return rapport;

        var biensIds = biens
            .Select(b => b.Id)
            .ToList();

        // ========================================================
        // 2. RÉCUPÉRATION DES UNITÉS LOCATIVES
        // ========================================================

        var unites = await _repository.GetUnitesByBiensAsync(
            biensIds,
            cancellationToken);

        var unitesIds = unites
            .Select(u => u.Id)
            .ToList();

        // ========================================================
        // 3. OCCUPATION À LA DATE DE FIN DU RAPPORT
        // ========================================================

        var unitesOccupeesIds =
            await _repository.GetUnitesOccupeesALaDateAsync(
                unitesIds,
                fin,
                cancellationToken);

        var unitesOccupees = unitesOccupeesIds.ToHashSet();

        // ========================================================
        // 4. PAIEMENTS LOCATIFS CONFIRMÉS
        // ========================================================

        var paiements = await _repository.GetPaiementsConfirmesAsync(
            unitesIds,
            debut,
            finExclusive,
            cancellationToken);

        // ========================================================
        // 5. CHARGES ET PAIEMENTS DES CHARGES
        // ========================================================

        var depenses = await _repository.GetChargesByBiensAsync(
            biensIds,
            cancellationToken);

        // IMPORTANT :
        // Le repository doit charger la navigation Paiements
        // de chaque ChargeBien.
        //
        // Les paiements supprimés logiquement sont exclus.

        // ========================================================
        // 6. INITIALISATION DES RÉSULTATS PAR BIEN
        // ========================================================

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

        // ========================================================
        // 7. INDICATEURS D'OCCUPATION
        // ========================================================

        foreach (var bien in biens)
        {
            var resultat = resultats[bien.Id];

            var unitesBien = unites
                .Where(u => u.BienImmobilierId == bien.Id)
                .ToList();

            resultat.NombreUnites = unitesBien.Count;

            resultat.NombreUnitesOccupees = unitesBien
                .Count(u => unitesOccupees.Contains(u.Id));

            resultat.NombreUnitesDisponibles = unitesBien
                .Count(u =>
                    u.Statut == StatutDisponibilite.Disponible &&
                    !unitesOccupees.Contains(u.Id));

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

        // ========================================================
        // 8. VENTILATION DES ENCAISSEMENTS LOCATIFS
        // ========================================================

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

        // ========================================================
        // 9. CALCUL DES DÉPENSES ENGAGÉES ET PAYÉES
        // ========================================================

        foreach (var depense in depenses)
        {
            if (!resultats.TryGetValue(
                depense.BienImmobilierId,
                out var resultat))
            {
                continue;
            }

            // ----------------------------------------------------
            // Dépenses engagées pendant la période
            // ----------------------------------------------------

            if (depense.DateDepense >= debut &&
                depense.DateDepense < finExclusive)
            {
                resultat.TotalDepensesEngagees +=
                    depense.MontantTTC;
            }

            // ----------------------------------------------------
            // Paiements réellement effectués pendant la période
            // ----------------------------------------------------

            var montantPayePendantPeriode = depense.Paiements
                .Where(p =>
                    !p.EstSupprime &&
                    p.DatePaiement >= debut &&
                    p.DatePaiement < finExclusive)
                .Sum(p => p.MontantPaye);

            resultat.TotalDepensesPayees +=
                montantPayePendantPeriode;
        }

        // ========================================================
        // 10. CALCUL DES RÉSULTATS OPÉRATIONNELS
        // ========================================================

        foreach (var resultat in resultats.Values)
        {
            // Les cautions ne sont pas des revenus d'exploitation.
            var revenusExploitation =
                resultat.TotalLoyersEncaisse
                + resultat.TotalChargesLocativesEncaisse
                + resultat.TotalAutresEncaissements;

            // Résultat opérationnel de trésorerie :
            // Revenus encaissés - dépenses effectivement payées
            // - frais de transaction.

            resultat.ResultatOperationnelTresorerie =
                revenusExploitation
                - resultat.TotalDepensesPayees
                - resultat.TotalFraisTransaction;

            // Résultat opérationnel après dépenses engagées :
            // Revenus encaissés - dépenses engagées
            // - frais de transaction.

            resultat.ResultatOperationnelEngage =
                revenusExploitation
                - resultat.TotalDepensesEngagees
                - resultat.TotalFraisTransaction;

            // Compatibilité avec les anciennes utilisations.

            resultat.ResultatNetOperationnel =
                resultat.ResultatOperationnelTresorerie;

            // Rendements calculés sur le résultat de trésorerie.

            resultat.RendementSurAcquisition =
                CalculerRendement(
                    resultat.ResultatOperationnelTresorerie,
                    resultat.ValeurAcquisition);

            resultat.RendementSurValeurEstimee =
                CalculerRendement(
                    resultat.ResultatOperationnelTresorerie,
                    resultat.ValeurEstimee);
        }

        // ========================================================
        // 11. VENTILATION DES CHARGES PAR TYPE
        // ========================================================

        foreach (var resultat in resultats.Values)
        {
            var depensesBien = depenses
                .Where(d =>
                    d.BienImmobilierId == resultat.BienImmobilierId)
                .ToList();

            resultat.VentilationCharges = depensesBien
                .GroupBy(d => d.TypeCharge)
                .Select(g =>
                {
                    // Montant engagé pendant la période.
                    var depensesEngagees = g
                        .Where(d =>
                            d.DateDepense >= debut &&
                            d.DateDepense < finExclusive)
                        .ToList();

                    var montantEngage = depensesEngagees
                        .Sum(d => d.MontantTTC);

                    // Paiements réellement effectués pendant la période.
                    // Ils peuvent concerner des charges engagées
                    // avant la période du rapport.

                    var montantPaye = g
                        .SelectMany(d => d.Paiements)
                        .Where(p =>
                            !p.EstSupprime &&
                            p.DatePaiement >= debut &&
                            p.DatePaiement < finExclusive)
                        .Sum(p => p.MontantPaye);

                    return new VentilationChargeRentabiliteDto
                    {
                        TypeCharge = g.Key,

                        MontantEngage = montantEngage,

                        MontantPaye = montantPaye,

                        NombreDepenses = depensesEngagees.Count
                    };
                })
                // Conserver uniquement les catégories
                // ayant une activité pendant la période.
                .Where(c =>
                    c.MontantEngage > 0m ||
                    c.MontantPaye > 0m)
                .OrderByDescending(c => c.MontantEngage)
                .ToList();
        }

        // ========================================================
        // 12. CONSTRUCTION DE LA LISTE DES BIENS
        // ========================================================

        rapport.Biens = resultats.Values
            .OrderBy(b => b.Nom)
            .ToList();

        // ========================================================
        // 13. SYNTHÈSE GLOBALE
        // ========================================================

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

        synthese.ResultatOperationnelTresorerie =
            rapport.Biens.Sum(b => b.ResultatOperationnelTresorerie);

        synthese.ResultatOperationnelEngage =
            rapport.Biens.Sum(b => b.ResultatOperationnelEngage);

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

    // ============================================================
    // CALCUL DU RENDEMENT
    // ============================================================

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
