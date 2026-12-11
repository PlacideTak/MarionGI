namespace MarionGI.Application.Dtos.Rapports;

public class IncidentParPrioriteDto
{
    public string Priorite { get; set; } = string.Empty;

    public int NombreIncidents { get; set; }

    public decimal Pourcentage { get; set; }
}