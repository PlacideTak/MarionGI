using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Enums;
using System.Globalization;

namespace MarionGI.Application.Services.Rapports;

public class RapportMaintenanceService : IRapportMaintenanceService
{
    private readonly IRapportMaintenanceRepository _repository;

    private static readonly CultureInfo CultureFr =
        CultureInfo.GetCultureInfo("fr-FR");

    public RapportMaintenanceService(
        IRapportMaintenanceRepository repository)
    {
        _repository = repository;
    }

    public async Task<RapportMaintenanceDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est invalide.",
                nameof(societeId));

        if (dateDebut.Date > dateFin.Date)
            throw new ArgumentException(
                "La date de début doit être antérieure ou égale à la date de fin.");

        var incidents = await _repository.ObtenirIncidentsAsync(
            societeId,
            dateDebut.Date,
            dateFin.Date,
            cancellationToken);

        var total = incidents.Count;

        int CompterStatut(StatutIncident statut) =>
            incidents.Count(i => i.Statut == statut);

        int resolus = CompterStatut(StatutIncident.Resolu);
        int clotures = CompterStatut(StatutIncident.Cloture);

        int nonResolus = total - resolus - clotures;

        decimal Pourcentage(int nombre) =>
            total == 0
                ? 0
                : Math.Round(nombre * 100m / total, 2);

        decimal coutEstimeTotal =
            incidents.Sum(i => i.CoutEstime ?? 0m);

        decimal totalDevis =
            incidents.Sum(i => i.Intervenants.Sum(x => x.MontantDevis ?? 0m));

        decimal totalFactures =
            incidents.Sum(i => i.Intervenants.Sum(x => x.MontantFacture ?? 0m));

        var rapport = new RapportMaintenanceDto
        {
            DateDebut = dateDebut.Date,
            DateFin = dateFin.Date,

            Synthese = new SyntheseMaintenanceDto
            {
                NombreIncidents = total,
                NombreOuverts = CompterStatut(StatutIncident.Ouvert),
                NombreEnCours = CompterStatut(StatutIncident.EnCours),
                NombreEnAttenteValidation =
                    CompterStatut(StatutIncident.EnAttenteValidation),
                NombreResolus = resolus,
                NombreClotures = clotures,
                NombreNonResolus = nonResolus,

                TauxResolution = Pourcentage(resolus + clotures),

                CoutEstimeTotal = coutEstimeTotal,
                TotalDevis = totalDevis,
                TotalFactures = totalFactures
            },

            RepartitionCategories = Enum.GetValues<CategorieIncident>()
                .Select(categorie =>
                {
                    int nombre = incidents.Count(i => i.Categorie == categorie);

                    return new IncidentParCategorieDto
                    {
                        Categorie = LibelleCategorie(categorie),
                        NombreIncidents = nombre,
                        Pourcentage = Pourcentage(nombre)
                    };
                })
                .ToList(),

            RepartitionPriorites = Enum.GetValues<PrioriteIncident>()
                .Select(priorite =>
                {
                    int nombre = incidents.Count(i => i.Priorite == priorite);

                    return new IncidentParPrioriteDto
                    {
                        Priorite = priorite.ToString(),
                        NombreIncidents = nombre,
                        Pourcentage = Pourcentage(nombre)
                    };
                })
                .ToList(),

            RepartitionStatuts = Enum.GetValues<StatutIncident>()
                .Select(statut =>
                {
                    int nombre = CompterStatut(statut);

                    return new IncidentParStatutDto
                    {
                        Statut = LibelleStatut(statut),
                        NombreIncidents = nombre,
                        Pourcentage = Pourcentage(nombre)
                    };
                })
                .ToList(),

            IncidentsParBien = incidents
                .GroupBy(i => new
                {
                    i.BienImmobilierId,
                    i.BienImmobilier.Nom
                })
                .Select(g => new IncidentParBienDto
                {
                    BienImmobilierId = g.Key.BienImmobilierId,
                    NomBien = g.Key.Nom,
                    NombreIncidents = g.Count(),
                    NombreResolus = g.Count(i =>
                        i.Statut == StatutIncident.Resolu ||
                        i.Statut == StatutIncident.Cloture),
                    NombreEnCours = g.Count(i =>
                        i.Statut == StatutIncident.EnCours),
                    CoutEstime = g.Sum(i => i.CoutEstime ?? 0m),
                    TotalDevis = g.Sum(i =>
                        i.Intervenants.Sum(x => x.MontantDevis ?? 0m)),
                    TotalFactures = g.Sum(i =>
                        i.Intervenants.Sum(x => x.MontantFacture ?? 0m))
                })
                .OrderByDescending(x => x.NombreIncidents)
                .ToList(),

            EvolutionMensuelle = GenererEvolutionMensuelle(
                incidents,
                dateDebut.Date,
                dateFin.Date),

            Interventions = GenererAnalyseInterventions(incidents),

            Imputabilite = GenererAnalyseImputabilite(
                incidents,
                total,
                Pourcentage)
        };

        return rapport;
    }

    private static List<EvolutionMensuelleIncidentsDto>
        GenererEvolutionMensuelle(
            List<MarionGI.Domain.Entities.TicketIncident> incidents,
            DateTime dateDebut,
            DateTime dateFin)
    {
        var resultat = new List<EvolutionMensuelleIncidentsDto>();

        var debut = new DateTime(dateDebut.Year, dateDebut.Month, 1);
        var fin = new DateTime(dateFin.Year, dateFin.Month, 1);

        for (var mois = debut; mois <= fin; mois = mois.AddMonths(1))
        {
            var incidentsMois = incidents
                .Where(i =>
                    i.DateIncident.Year == mois.Year &&
                    i.DateIncident.Month == mois.Month)
                .ToList();

            resultat.Add(new EvolutionMensuelleIncidentsDto
            {
                Annee = mois.Year,
                Mois = mois.Month,
                LibelleMois = CultureFr.TextInfo.ToTitleCase(
                    mois.ToString("MMMM yyyy", CultureFr)),
                NombreIncidents = incidentsMois.Count,
                NombreResolus = incidentsMois.Count(i =>
                    i.Statut == StatutIncident.Resolu ||
                    i.Statut == StatutIncident.Cloture),
                CoutEstime = incidentsMois.Sum(i => i.CoutEstime ?? 0m),
                TotalFactures = incidentsMois.Sum(i =>
                    i.Intervenants.Sum(x => x.MontantFacture ?? 0m))
            });
        }

        return resultat;
    }

    private static AnalyseInterventionsDto GenererAnalyseInterventions(
        List<MarionGI.Domain.Entities.TicketIncident> incidents)
    {
        var interventions = incidents
            .SelectMany(i => i.Intervenants)
            .ToList();

        var terminees = interventions
            .Where(i =>
                i.DateIntervention.HasValue &&
                i.DateFinIntervention.HasValue &&
                i.DateFinIntervention.Value >= i.DateIntervention.Value)
            .ToList();

        var durees = terminees
            .Select(i =>
                (i.DateFinIntervention!.Value -
                 i.DateIntervention!.Value).TotalDays)
            .ToList();

        return new AnalyseInterventionsDto
        {
            NombrePrestatairesAffectes = interventions
                .Select(i => i.PrestataireId)
                .Distinct()
                .Count(),

            NombreInterventionsAssignees = interventions.Count,

            NombreInterventionsCommencees = interventions.Count(i =>
                i.DateIntervention.HasValue),

            NombreInterventionsTerminees = terminees.Count,

            TotalDevis = interventions.Sum(i => i.MontantDevis ?? 0m),

            TotalFactures = interventions.Sum(i => i.MontantFacture ?? 0m),

            DureeMoyenneInterventionJours = durees.Count == 0
                ? 0
                : Math.Round((decimal)durees.Average(), 2)
        };
    }

    private static AnalyseImputabiliteDto GenererAnalyseImputabilite(
        List<MarionGI.Domain.Entities.TicketIncident> incidents,
        int total,
        Func<int, decimal> pourcentage)
    {
        int societe = incidents.Count(i =>
            i.ImputableA == ImputabiliteIncident.Societe);

        int locataire = incidents.Count(i =>
            i.ImputableA == ImputabiliteIncident.Locataire);

        int indetermine = incidents.Count(i =>
            i.ImputableA == ImputabiliteIncident.Indeterminee);

        return new AnalyseImputabiliteDto
        {
            NombreImputablesSociete = societe,
            NombreImputablesLocataire = locataire,
            NombreIndetermines = indetermine,

            PourcentageSociete = pourcentage(societe),
            PourcentageLocataire = pourcentage(locataire),
            PourcentageIndetermine = pourcentage(indetermine)
        };
    }

    private static string LibelleCategorie(CategorieIncident categorie)
    {
        return categorie switch
        {
            CategorieIncident.Plomberie => "Plomberie",
            CategorieIncident.Electricite => "Électricité",
            CategorieIncident.Maconnerie => "Maçonnerie",
            CategorieIncident.Securite => "Sécurité",
            CategorieIncident.Autre => "Autre",
            _ => categorie.ToString()
        };
    }

    private static string LibelleStatut(StatutIncident statut)
    {
        return statut switch
        {
            StatutIncident.Ouvert => "Ouvert",
            StatutIncident.EnCours => "En cours",
            StatutIncident.EnAttenteValidation => "En attente de validation",
            StatutIncident.Resolu => "Résolu",
            StatutIncident.Cloture => "Clôturé",
            _ => statut.ToString()
        };
    }
}
