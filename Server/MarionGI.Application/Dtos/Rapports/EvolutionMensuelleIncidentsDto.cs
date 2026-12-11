namespace MarionGI.Application.Dtos.Rapports;

public class EvolutionMensuelleIncidentsDto
{
    public int Annee { get; set; }

    public int Mois { get; set; }

    public string LibelleMois { get; set; } = string.Empty;

    public int NombreIncidents { get; set; }

    public int NombreResolus { get; set; }

    public decimal CoutEstime { get; set; }

    public decimal TotalFactures { get; set; }
}