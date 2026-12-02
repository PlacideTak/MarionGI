using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Infrastructure.Services.Rapports;

public class RapportEtatLocatifService : IRapportEtatLocatifService
{
    private readonly IRapportEtatLocatifRepository _repository;

    public RapportEtatLocatifService(
        IRapportEtatLocatifRepository repository)
    {
        _repository = repository;
    }

    public async Task<RapportEtatLocatifDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateRapport,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
        {
            throw new ArgumentException(
                "La société est obligatoire.",
                nameof(societeId));
        }

        var date = dateRapport.Date;

        var rapport = new RapportEtatLocatifDto
        {
            DateRapport = date
        };

        // 1. Récupération des biens de la société.
        var biens = await _repository.GetBiensBySocieteAsync(
            societeId,
            cancellationToken);

        rapport.NombreBiens = biens.Count;

        if (biens.Count == 0)
            return rapport;

        var biensIds = biens
            .Select(b => b.Id)
            .ToList();

        // 2. Récupération des unités locatives.
        var unites = await _repository.GetUnitesByBiensAsync(
            biensIds,
            cancellationToken);

        rapport.NombreUnites = unites.Count;

        if (unites.Count == 0)
            return rapport;

        var unitesIds = unites
            .Select(u => u.Id)
            .ToList();

        // 3. Récupération des contrats couvrant la date.
        var contrats = await _repository.GetContratsCouvrantDateAsync(
            unitesIds,
            date,
            cancellationToken);

        var contratsParUnite = contrats
            .GroupBy(c => c.UniteLocativeId)
            .ToDictionary(
                g => g.Key,
                g => g.ToList());

        // 4. Récupération de l'historique des statuts.
        var historiques = await _repository.GetHistoriquesStatutsAsync(
            unitesIds,
            date,
            cancellationToken);

        var historiquesParUnite = historiques
            .GroupBy(h => h.UniteLocativeId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(h => h.DateChangement)
                    .ThenByDescending(h => h.Id)
                    .First());

        // 5. Construction du rapport par bien.
        foreach (var bien in biens)
        {
            var resultatBien = new BienEtatLocatifDto
            {
                BienImmobilierId = bien.Id,
                Reference = bien.Reference,
                Nom = bien.Nom,
                Adresse = bien.Adresse,
                Ville = bien.Ville,
                Quartier = bien.Quartier,
                TypeBien = bien.Type.ToString()
            };

            var unitesBien = unites
                .Where(u => u.BienImmobilierId == bien.Id)
                .ToList();

            // 6. Construction du rapport par unité.
            foreach (var unite in unitesBien)
            {
                contratsParUnite.TryGetValue(
                    unite.Id,
                    out var contratsUnite);

                contratsUnite ??= [];

                historiquesParUnite.TryGetValue(
                    unite.Id,
                    out var historique);

                var resultatUnite = ConstruireUniteDto(
                    unite,
                    contratsUnite,
                    historique,
                    date);

                resultatBien.Unites.Add(resultatUnite);

                // Synthèse par bien.
                if (resultatUnite.EstLouee)
                {
                    resultatBien.NombreUnitesLouees++;

                    resultatBien.TotalLoyersMensuelsContractuels +=
                        resultatUnite.LoyerMensuelContractuel ?? 0m;

                    resultatBien.TotalChargesLocativesMensuellesContractuelles +=
                        resultatUnite.ChargesLocativesMensuellesContractuelles ?? 0m;
                }
                else
                {
                    resultatBien.TotalLoyersMensuelsPotentiels +=
                        resultatUnite.LoyerMensuelPotentiel;

                    resultatBien.TotalChargesLocativesMensuellesPotentielles +=
                        resultatUnite.ChargesLocativesMensuellesPotentielles;
                }

                if (resultatUnite.Statut == StatutDisponibilite.Disponible.ToString())
                    resultatBien.NombreUnitesDisponibles++;

                if (resultatUnite.Statut == StatutDisponibilite.Reserve.ToString())
                    resultatBien.NombreUnitesReservees++;

                if (resultatUnite.Statut == StatutDisponibilite.EnTravaux.ToString())
                    resultatBien.NombreUnitesEnTravaux++;

                if (resultatUnite.EstEnAnomalie)
                    resultatBien.NombreAnomalies++;
            }

            // 7. Taux d'occupation du bien.
            resultatBien.NombreUnites = unitesBien.Count;

            resultatBien.TauxOccupation =
                resultatBien.NombreUnites > 0
                    ? Math.Round(
                        (decimal)resultatBien.NombreUnitesLouees /
                        resultatBien.NombreUnites * 100m,
                        2)
                    : 0m;

            rapport.Biens.Add(resultatBien);
        }

        // 8. Synthèse globale.
        rapport.NombreUnitesLouees =
            rapport.Biens.Sum(b => b.NombreUnitesLouees);

        rapport.NombreUnitesDisponibles =
            rapport.Biens.Sum(b => b.NombreUnitesDisponibles);

        rapport.NombreUnitesReservees =
            rapport.Biens.Sum(b => b.NombreUnitesReservees);

        rapport.NombreUnitesEnTravaux =
            rapport.Biens.Sum(b => b.NombreUnitesEnTravaux);

        rapport.NombreAnomalies =
            rapport.Biens.Sum(b => b.NombreAnomalies);

        rapport.TotalLoyersMensuelsContractuels =
            rapport.Biens.Sum(
                b => b.TotalLoyersMensuelsContractuels);

        rapport.TotalChargesLocativesMensuellesContractuelles =
            rapport.Biens.Sum(
                b => b.TotalChargesLocativesMensuellesContractuelles);

        rapport.TotalLoyersMensuelsPotentiels =
            rapport.Biens.Sum(
                b => b.TotalLoyersMensuelsPotentiels);

        rapport.TotalChargesLocativesMensuellesPotentielles =
            rapport.Biens.Sum(
                b => b.TotalChargesLocativesMensuellesPotentielles);

        rapport.TauxOccupation = rapport.NombreUnites > 0
            ? Math.Round(
                (decimal)rapport.NombreUnitesLouees /
                rapport.NombreUnites * 100m,
                2)
            : 0m;

        return rapport;
    }

    // ============================================================
    // CONSTRUIRE LE DTO D'UNE UNITÉ
    // ============================================================

    private static UniteEtatLocatifDto ConstruireUniteDto(
        UniteLocative unite,
        List<Contrat> contrats,
        HistoriqueStatutUniteLocative? historique,
        DateTime dateRapport)
    {
        var resultat = new UniteEtatLocatifDto
        {
            UniteLocativeId = unite.Id,
            Reference = unite.Reference,
            TypeUnite = unite.Type.ToString(),
            Superficie = unite.Superficie,
            NombrePieces = unite.NombrePieces,
            Etage = unite.Etage,

            LoyerMensuelPotentiel = unite.Loyer,

            ChargesLocativesMensuellesPotentielles =
                unite.ChargesLocativesMensuelles ?? 0m
        };

        var anomalies = new List<string>();

        // Plusieurs contrats couvrent la même date.
        if (contrats.Count > 1)
        {
            resultat.EstEnAnomalie = true;

            anomalies.Add(
                "Plusieurs contrats couvrent cette unité à la date du rapport.");
        }

        // Un seul contrat couvre la date.
        if (contrats.Count == 1)
        {
            var contrat = contrats[0];

            resultat.EstLouee = true;
            resultat.Statut = StatutDisponibilite.Loue.ToString();

            resultat.ContratId = contrat.Id;
            resultat.ReferenceContrat = contrat.Reference;

            resultat.LocataireId = contrat.LocataireId;

            resultat.NomLocataire = contrat.Locataire == null
                ? null
                : $"{contrat.Locataire.Prenom} {contrat.Locataire.Nom}".Trim();

            resultat.DateDebutContrat = contrat.DateDebut;
            resultat.DateFinContrat = contrat.DateFin;
            resultat.DateResiliation = contrat.DateResiliation;

            resultat.LoyerMensuelContractuel =
                contrat.MontantLoyer;

            resultat.ChargesLocativesMensuellesContractuelles =
                contrat.MontantChargesLocatives ?? 0m;
        }
        else if (contrats.Count > 1)
        {
            // L'unité est occupée, mais les informations contractuelles
            // sont incohérentes. Aucun contrat n'est choisi arbitrairement.
            resultat.EstLouee = true;
            resultat.Statut = StatutDisponibilite.Loue.ToString();
        }
        else
        {
            // Aucun contrat ne couvre la date.
            // On recherche le dernier statut historique connu.
            if (historique != null)
            {
                resultat.Statut = historique.NouveauStatut.ToString();

                resultat.EstLouee =
                    historique.NouveauStatut == StatutDisponibilite.Loue;

                // Une unité historiquement louée sans contrat couvrant
                // la date constitue une anomalie.
                if (resultat.EstLouee)
                {
                    resultat.EstEnAnomalie = true;

                    anomalies.Add(
                        "L'unité est historiquement marquée comme louée, " +
                        "mais aucun contrat ne couvre la date du rapport.");
                }
            }
            else
            {
                // Aucun historique disponible.
                // Le statut actuel ne peut servir de référence fiable
                // pour reconstituer une date passée.
                resultat.Statut = "Inconnu";

                resultat.EstEnAnomalie = true;

                anomalies.Add(
                    "Aucun historique de statut n'est disponible " +
                    "pour cette unité à la date du rapport.");

                // Pour un rapport à la date du jour uniquement,
                // le statut actuel peut servir de valeur de secours.
                if (dateRapport == DateTime.Today)
                {
                    resultat.Statut = unite.Statut.ToString();

                    resultat.EstLouee =
                        unite.Statut == StatutDisponibilite.Loue;

                    if (resultat.EstLouee)
                    {
                        anomalies.Add(
                            "L'unité est marquée comme louée actuellement, " +
                            "mais aucun contrat ne couvre la date du rapport.");
                    }
                }
            }
        }

        resultat.DescriptionAnomalie = anomalies.Count > 0
            ? string.Join(" ", anomalies)
            : null;

        return resultat;
    }
}
