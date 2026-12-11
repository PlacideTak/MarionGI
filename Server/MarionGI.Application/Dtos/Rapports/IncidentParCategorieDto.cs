namespace MarionGI.Application.Dtos.Rapports;

public class IncidentParCategorieDto
{
    public string Categorie { get; set; } = string.Empty;

    public int NombreIncidents { get; set; }

    public decimal Pourcentage { get; set; }
}