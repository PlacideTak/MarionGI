namespace MarionGI.Application.Dtos.Rapports;

public class IncidentParBienDto
{
    public Guid BienImmobilierId { get; set; }

    public string NomBien { get; set; } = string.Empty;

    public int NombreIncidents { get; set; }

    public int NombreResolus { get; set; }

    public int NombreEnCours { get; set; }

    public decimal CoutEstime { get; set; }

    public decimal TotalDevis { get; set; }

    public decimal TotalFactures { get; set; }
}