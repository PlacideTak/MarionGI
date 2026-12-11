namespace MarionGI.Application.Dtos.Rapports;

public class RapportMaintenanceDto
{
    public DateTime DateDebut { get; set; }

    public DateTime DateFin { get; set; }

    public SyntheseMaintenanceDto Synthese { get; set; } = new();

    public List<IncidentParCategorieDto> RepartitionCategories { get; set; } = [];

    public List<IncidentParPrioriteDto> RepartitionPriorites { get; set; } = [];

    public List<IncidentParStatutDto> RepartitionStatuts { get; set; } = [];

    public List<IncidentParBienDto> IncidentsParBien { get; set; } = [];

    public List<EvolutionMensuelleIncidentsDto> EvolutionMensuelle { get; set; } = [];

    public AnalyseInterventionsDto Interventions { get; set; } = new();

    public AnalyseImputabiliteDto Imputabilite { get; set; } = new();
}
