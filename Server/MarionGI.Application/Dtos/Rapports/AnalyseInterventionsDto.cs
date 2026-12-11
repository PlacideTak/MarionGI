namespace MarionGI.Application.Dtos.Rapports;

public class AnalyseInterventionsDto
{
    public int NombrePrestatairesAffectes { get; set; }

    public int NombreInterventionsAssignees { get; set; }

    public int NombreInterventionsCommencees { get; set; }

    public int NombreInterventionsTerminees { get; set; }

    public decimal TotalDevis { get; set; }

    public decimal TotalFactures { get; set; }

    public decimal DureeMoyenneInterventionJours { get; set; }
}
