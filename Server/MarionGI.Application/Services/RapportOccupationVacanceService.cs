using System.Globalization;
using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application.Services;

public class RapportOccupationVacanceService
    : IRapportOccupationVacanceService
{
    private readonly IRapportOccupationVacanceRepository _repository;

    private static readonly CultureInfo CultureFrancaise =
        CultureInfo.GetCultureInfo("fr-FR");

    private readonly TimeZoneInfo _fuseauHoraire;

    public RapportOccupationVacanceService(
        IRapportOccupationVacanceRepository repository)
    {
        _repository = repository;

        _fuseauHoraire = ObtenirFuseauHoraireCameroun();
    }

    public async Task<RapportOccupationVacanceDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        Guid? bienImmobilierId = null,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.");

        var debut = dateDebut.Date;
        var fin = dateFin.Date;

        if (debut > fin)
            throw new ArgumentException(
                "La date de début doit être antérieure ou égale à la date de fin.");

        var finExclusive = fin.AddDays(1);

        // ============================================================
        // 1. RÉCUPÉRATION DES BIENS
        // ============================================================

        var biens = await _repository.GetBiensBySocieteAsync(
            societeId,
            bienImmobilierId,
            cancellationToken);

        var biensIds = biens
            .Select(b => b.Id)
            .ToList();

        // ============================================================
        // 2. RÉCUPÉRATION DES UNITÉS
        // ============================================================

        var unites = await _repository.GetUnitesByBiensAsync(
            biensIds,
            cancellationToken);

        var unitesIds = unites
            .Select(u => u.Id)
            .ToList();

        // ============================================================
        // 3. RÉCUPÉRATION DES CONTRATS DE LA PÉRIODE
        // ============================================================

        var contratsPeriode =
            await _repository.GetContratsByUnitesEtPeriodeAsync(
                unitesIds,
                debut,
                finExclusive,
                cancellationToken);

        // ============================================================
        // 4. RÉCUPÉRATION DES CONTRATS ANTÉRIEURS
        // ============================================================

        var contratsAnterieurs =
            await _repository.GetContratsAnterieursAsync(
                unitesIds,
                debut,
                cancellationToken);

        var contrats = contratsPeriode
            .Concat(contratsAnterieurs)
            .GroupBy(c => c.Id)
            .Select(g => g.First())
            .ToList();

        // ============================================================
        // 5. RÉCUPÉRATION DES HISTORIQUES DE STATUT
        // ============================================================

        var historiques =
            await _repository.GetHistoriquesStatutsByUnitesAsync(
                unitesIds,
                finExclusive,
                cancellationToken);

        var contratsParUnite = contrats
            .GroupBy(c => c.UniteLocativeId)
            .ToDictionary(
                g => g.Key,
                g => g.ToList());

        var historiquesParUnite = historiques
            .GroupBy(h => h.UniteLocativeId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .OrderBy(h => ConvertirDateHistorique(h.DateChangement))
                    .ToList());

        var biensParId = biens.ToDictionary(b => b.Id);

        // ============================================================
        // 6. DATE COURANTE AU CAMEROUN
        // ============================================================

        var maintenantUtc = DateTime.UtcNow;

        var aujourdHui = TimeZoneInfo
            .ConvertTimeFromUtc(maintenantUtc, _fuseauHoraire)
            .Date;

        // ============================================================
        // 7. CONSTRUCTION DU RAPPORT
        // ============================================================

        var rapport = new RapportOccupationVacanceDto
        {
            DateDebut = debut,
            DateFin = fin,
            DateGeneration = maintenantUtc,
            BienImmobilierId = bienImmobilierId
        };

        // ============================================================
        // 8. SYNTHÈSE ACTUELLE
        // ============================================================

        rapport.Synthese = CalculerSynthese(
            unites,
            aujourdHui);

        // ============================================================
        // 9. RÉPARTITION DES STATUTS
        // ============================================================

        rapport.RepartitionStatuts = CalculerRepartitionStatuts(
            unites);

        // ============================================================
        // 10. ÉVOLUTION MENSUELLE
        // ============================================================

        rapport.EvolutionMensuelle = CalculerEvolutionMensuelle(
         unites,
         contratsParUnite,
         historiquesParUnite,
         debut,
         fin);

        rapport.Synthese.TauxOccupationMoyenPeriode =
            CalculerTauxOccupationMoyenPeriode(
                rapport.EvolutionMensuelle,
                debut,
                fin);
        // ============================================================
        // 11. COMPARAISON DES BIENS
        // ============================================================

        rapport.Biens = CalculerOccupationParBien(
            biens,
            unites);

        // ============================================================
        // 12. UNITÉS ACTUELLEMENT VACANTES
        // ============================================================

        rapport.UnitesVacantes = CalculerUnitesVacantes(
            unites,
            contratsParUnite,
            historiquesParUnite,
            biensParId,
            aujourdHui);

        return rapport;
    }

    private static decimal CalculerTauxOccupationMoyenPeriode(
     ICollection<EvolutionOccupationMensuelleDto> evolutions,
     DateTime debut,
     DateTime fin)
    {
        decimal unitesOccupeesJours = 0;
        decimal unitesExploitablesJours = 0;

        foreach (var evolution in evolutions)
        {
            var debutMois = new DateTime(
                evolution.Annee,
                evolution.Mois,
                1);

            var finMois = debutMois
                .AddMonths(1)
                .AddDays(-1);

            var debutCalcul = debut > debutMois
                ? debut
                : debutMois;

            var finCalcul = fin < finMois
                ? fin
                : finMois;

            var nombreJours =
                (finCalcul - debutCalcul).Days + 1;

            if (nombreJours <= 0)
                continue;

            unitesOccupeesJours +=
                evolution.NombreUnitesOccupeesMoyen *
                nombreJours;

            unitesExploitablesJours +=
                evolution.NombreUnitesExploitablesMoyen *
                nombreJours;
        }

        if (unitesExploitablesJours <= 0)
            return 0;

        return Math.Round(
            unitesOccupeesJours /
            unitesExploitablesJours * 100m,
            2);
    }

    // ================================================================
    // SYNTHÈSE
    // ================================================================

    private static SyntheseOccupationDto CalculerSynthese(
        List<UniteLocative> unites,
        DateTime aujourdHui)
    {
        var louees = unites.Count(u =>
            u.Statut == StatutDisponibilite.Loue);

        var disponibles = unites.Count(u =>
            u.Statut == StatutDisponibilite.Disponible);

        var reservees = unites.Count(u =>
            u.Statut == StatutDisponibilite.Reserve);

        var enTravaux = unites.Count(u =>
            u.Statut == StatutDisponibilite.EnTravaux);

        var exploitables = louees + disponibles;

        var tauxOccupation = CalculerPourcentage(
            louees,
            exploitables);

        var tauxVacance = CalculerPourcentage(
            disponibles,
            exploitables);

        var potentielLocatif = unites
            .Where(u =>
                u.Statut == StatutDisponibilite.Disponible)
            .Sum(u => u.Loyer);

        return new SyntheseOccupationDto
        {
            NombreTotalUnites = unites.Count,

            NombreUnitesLouees = louees,

            NombreUnitesDisponibles = disponibles,

            NombreUnitesReservees = reservees,

            NombreUnitesEnTravaux = enTravaux,

            NombreUnitesExploitables = exploitables,

            TauxOccupationActuel = tauxOccupation,

            TauxVacanceActuel = tauxVacance,

            PotentielLocatifMensuel = potentielLocatif
        };
    }

    // ================================================================
    // RÉPARTITION DES STATUTS
    // ================================================================

    private static List<RepartitionOccupationDto>
        CalculerRepartitionStatuts(
            List<UniteLocative> unites)
    {
        var statuts = new[]
        {
            StatutDisponibilite.Loue,
            StatutDisponibilite.Disponible,
            StatutDisponibilite.Reserve,
            StatutDisponibilite.EnTravaux
        };

        return statuts
            .Select(statut =>
            {
                var nombre = unites.Count(u =>
                    u.Statut == statut);

                return new RepartitionOccupationDto
                {
                    Statut = statut,

                    Libelle = ObtenirLibelleStatut(statut),

                    NombreUnites = nombre,

                    Pourcentage = CalculerPourcentage(
                        nombre,
                        unites.Count)
                };
            })
            .ToList();
    }

    // ================================================================
    // ÉVOLUTION MENSUELLE
    // ================================================================

    private List<EvolutionOccupationMensuelleDto>
        CalculerEvolutionMensuelle(
            List<UniteLocative> unites,
            Dictionary<Guid, List<Contrat>> contratsParUnite,
            Dictionary<Guid, List<HistoriqueStatutUniteLocative>>
                historiquesParUnite,
            DateTime debut,
            DateTime fin)
    {
        var resultats =
            new List<EvolutionOccupationMensuelleDto>();

        var debutMois = new DateTime(
            debut.Year,
            debut.Month,
            1);

        while (debutMois <= fin)
        {
            var finMois = debutMois
                .AddMonths(1)
                .AddDays(-1);

            var debutCalcul = debut > debutMois
                ? debut
                : debutMois;

            var finCalcul = fin < finMois
                ? fin
                : finMois;

            decimal unitesExploitablesJours = 0;
            decimal unitesOccupeesJours = 0;

            for (
                var jour = debutCalcul;
                jour <= finCalcul;
                jour = jour.AddDays(1))
            {
                foreach (var unite in unites)
                {
                    var statut = ObtenirStatutAuJour(
                        unite,
                        jour,
                        contratsParUnite,
                        historiquesParUnite);

                    if (statut == StatutDisponibilite.Loue)
                    {
                        unitesExploitablesJours++;
                        unitesOccupeesJours++;
                    }
                    else if (
                        statut == StatutDisponibilite.Disponible)
                    {
                        unitesExploitablesJours++;
                    }
                }
            }

            var nombreJours = (finCalcul - debutCalcul).Days + 1;

            var nombreExploitablesMoyen =
                nombreJours > 0
                    ? unitesExploitablesJours / nombreJours
                    : 0;

            var nombreOccupeesMoyen =
                nombreJours > 0
                    ? unitesOccupeesJours / nombreJours
                    : 0;

            var tauxOccupation = CalculerPourcentage(
                unitesOccupeesJours,
                unitesExploitablesJours);

            resultats.Add(
                new EvolutionOccupationMensuelleDto
                {
                    Annee = debutMois.Year,

                    Mois = debutMois.Month,

                    LibelleMois = CultureFrancaise
                        .TextInfo
                        .ToTitleCase(
                            debutMois.ToString(
                                "MMMM yyyy",
                                CultureFrancaise)),

                    NombreUnitesExploitablesMoyen =
                        Math.Round(
                            nombreExploitablesMoyen,
                            2),

                    NombreUnitesOccupeesMoyen =
                        Math.Round(
                            nombreOccupeesMoyen,
                            2),

                    TauxOccupation = tauxOccupation,

                    TauxVacance = Math.Round(
                        100m - tauxOccupation,
                        2)
                });

            debutMois = debutMois.AddMonths(1);
        }

        return resultats;
    }

    // ================================================================
    // STATUT D'UNE UNITÉ À UNE DATE DONNÉE
    // ================================================================

    private StatutDisponibilite ObtenirStatutAuJour(
        UniteLocative unite,
        DateTime jour,
        Dictionary<Guid, List<Contrat>> contratsParUnite,
        Dictionary<Guid, List<HistoriqueStatutUniteLocative>>
            historiquesParUnite)
    {
        // ------------------------------------------------------------
        // 1. Un contrat valide signifie que l'unité est occupée.
        // ------------------------------------------------------------

        if (contratsParUnite.TryGetValue(
            unite.Id,
            out var contrats))
        {
            var contratOccupant = contrats
                .Where(c =>
                    c.DateDebut.Date <= jour &&
                    ObtenirDateFinEffective(c) >= jour)
                .OrderByDescending(c => c.DateDebut)
                .FirstOrDefault();

            if (contratOccupant != null)
                return StatutDisponibilite.Loue;
        }

        // ------------------------------------------------------------
        // 2. Sinon, on recherche le dernier statut historique.
        // ------------------------------------------------------------

        if (historiquesParUnite.TryGetValue(
            unite.Id,
            out var historiques))
        {
            var historique = historiques
                .Where(h =>
                    ConvertirDateHistorique(
                        h.DateChangement).Date <= jour)
                .OrderByDescending(h =>
                    ConvertirDateHistorique(
                        h.DateChangement))
                .FirstOrDefault();

            if (historique != null)
                return historique.NouveauStatut;
        }

        // ------------------------------------------------------------
        // 3. Repli sur le statut actuel si aucun historique n'existe.
        // ------------------------------------------------------------

        return unite.Statut;
    }

    // ================================================================
    // COMPARAISON PAR BIEN
    // ================================================================

    private static List<OccupationBienDto>
        CalculerOccupationParBien(
            List<BienImmobilier> biens,
            List<UniteLocative> unites)
    {
        var resultats = new List<OccupationBienDto>();

        foreach (var bien in biens)
        {
            var unitesBien = unites
                .Where(u =>
                    u.BienImmobilierId == bien.Id)
                .ToList();

            var louees = unitesBien.Count(u =>
                u.Statut == StatutDisponibilite.Loue);

            var disponibles = unitesBien.Count(u =>
                u.Statut == StatutDisponibilite.Disponible);

            var reservees = unitesBien.Count(u =>
                u.Statut == StatutDisponibilite.Reserve);

            var enTravaux = unitesBien.Count(u =>
                u.Statut == StatutDisponibilite.EnTravaux);

            var exploitables = louees + disponibles;

            var potentielLocatif = unitesBien
                .Where(u =>
                    u.Statut == StatutDisponibilite.Disponible)
                .Sum(u => u.Loyer);

            resultats.Add(
                new OccupationBienDto
                {
                    BienImmobilierId = bien.Id,

                    ReferenceBien = bien.Reference,

                    NomBien = bien.Nom,

                    NombreTotalUnites = unitesBien.Count,

                    NombreUnitesLouees = louees,

                    NombreUnitesDisponibles = disponibles,

                    NombreUnitesReservees = reservees,

                    NombreUnitesEnTravaux = enTravaux,

                    TauxOccupation = CalculerPourcentage(
                        louees,
                        exploitables),

                    PotentielLocatifMensuel = potentielLocatif
                });
        }

        return resultats
            .OrderByDescending(b => b.TauxOccupation)
            .ToList();
    }

    // ================================================================
    // UNITÉS VACANTES
    // ================================================================

    private List<UniteVacanteDto> CalculerUnitesVacantes(
        List<UniteLocative> unites,
        Dictionary<Guid, List<Contrat>> contratsParUnite,
        Dictionary<Guid, List<HistoriqueStatutUniteLocative>>
            historiquesParUnite,
        Dictionary<Guid, BienImmobilier> biensParId,
        DateTime aujourdHui)
    {
        var resultats = new List<UniteVacanteDto>();

        var unitesDisponibles = unites
            .Where(u =>
                u.Statut == StatutDisponibilite.Disponible)
            .ToList();

        foreach (var unite in unitesDisponibles)
        {
            if (!biensParId.TryGetValue(
                unite.BienImmobilierId,
                out var bien))
            {
                continue;
            }

            contratsParUnite.TryGetValue(
                unite.Id,
                out var contrats);

            historiquesParUnite.TryGetValue(
                unite.Id,
                out var historiques);

            contrats ??= [];
            historiques ??= [];

            // --------------------------------------------------------
            // Dernier contrat terminé
            // --------------------------------------------------------

            var dernierContrat = contrats
                .Where(c =>
                    ObtenirDateFinEffective(c) <= aujourdHui)
                .OrderByDescending(c =>
                    ObtenirDateFinEffective(c))
                .FirstOrDefault();

            DateTime? dateFinDernierContrat =
                dernierContrat == null
                    ? null
                    : ObtenirDateFinEffective(
                        dernierContrat);

            // --------------------------------------------------------
            // Dernière transition vers Disponible
            // --------------------------------------------------------

            var derniereDisponibilite = historiques
                .Where(h =>
                    h.NouveauStatut ==
                        StatutDisponibilite.Disponible &&
                    ConvertirDateHistorique(
                        h.DateChangement).Date <= aujourdHui)
                .OrderByDescending(h =>
                    ConvertirDateHistorique(
                        h.DateChangement))
                .FirstOrDefault();

            DateTime? dateDebutVacance = null;

            if (derniereDisponibilite != null)
            {
                dateDebutVacance = ConvertirDateHistorique(
                    derniereDisponibilite.DateChangement).Date;
            }
            else if (dateFinDernierContrat.HasValue)
            {
                dateDebutVacance =
                    dateFinDernierContrat.Value.Date.AddDays(1);
            }

            int? nombreJoursVacance = null;

            if (dateDebutVacance.HasValue)
            {
                nombreJoursVacance = Math.Max(
                    0,
                    (aujourdHui - dateDebutVacance.Value.Date).Days);
            }

            resultats.Add(
                new UniteVacanteDto
                {
                    UniteLocativeId = unite.Id,

                    BienImmobilierId = bien.Id,

                    NomBien = bien.Nom,

                    ReferenceBien = bien.Reference,

                    ReferenceUnite = unite.Reference,

                    TypeUnite = unite.Type,

                    Statut = unite.Statut,

                    DateDebutVacance = dateDebutVacance,

                    NombreJoursVacance = nombreJoursVacance,

                    DateFinDernierContrat =
                        dateFinDernierContrat,

                    LoyerMensuelPotentiel = unite.Loyer
                });
        }

        return resultats
            .OrderByDescending(u => u.NombreJoursVacance ?? 0)
            .ToList();
    }

    // ================================================================
    // DATE DE FIN EFFECTIVE DU CONTRAT
    // ================================================================

    private static DateTime ObtenirDateFinEffective(
        Contrat contrat)
    {
        var dateFin = contrat.DateFin.Date;

        if (contrat.DateResiliation.HasValue &&
            contrat.DateResiliation.Value.Date < dateFin)
        {
            dateFin = contrat.DateResiliation.Value.Date;
        }

        return dateFin;
    }

    // ================================================================
    // CONVERSION DE L'HISTORIQUE UTC EN DATE CAMEROUNAISE
    // ================================================================

    private DateTime ConvertirDateHistorique(
        DateTime dateUtc)
    {
        var dateAvecKindUtc = DateTime.SpecifyKind(
            dateUtc,
            DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(
            dateAvecKindUtc,
            _fuseauHoraire);
    }

    // ================================================================
    // FUSEAU HORAIRE DU CAMEROUN
    // ================================================================

    private static TimeZoneInfo ObtenirFuseauHoraireCameroun()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "Africa/Douala");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(
                "W. Central Africa Standard Time");
        }
    }

    // ================================================================
    // CALCUL DE POURCENTAGE
    // ================================================================

    private static decimal CalculerPourcentage(
        decimal numerateur,
        decimal denominateur)
    {
        if (denominateur <= 0)
            return 0;

        return Math.Round(
            numerateur / denominateur * 100m,
            2);
    }

    // ================================================================
    // LIBELLÉS DES STATUTS
    // ================================================================

    private static string ObtenirLibelleStatut(
        StatutDisponibilite statut)
    {
        return statut switch
        {
            StatutDisponibilite.Loue => "Louée",

            StatutDisponibilite.Disponible => "Disponible",

            StatutDisponibilite.Reserve => "Réservée",

            StatutDisponibilite.EnTravaux => "En travaux",

            _ => "Inconnu"
        };
    }
}