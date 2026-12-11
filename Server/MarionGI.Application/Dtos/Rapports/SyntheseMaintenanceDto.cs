namespace MarionGI.Application.Dtos.Rapports;

public class SyntheseMaintenanceDto
{
    public int NombreIncidents { get; set; }

    public int NombreOuverts { get; set; }

    public int NombreEnCours { get; set; }

    public int NombreEnAttenteValidation { get; set; }

    public int NombreResolus { get; set; }

    public int NombreClotures { get; set; }

    public int NombreNonResolus { get; set; }

    public decimal TauxResolution { get; set; }

    public decimal CoutEstimeTotal { get; set; }

    public decimal TotalDevis { get; set; }

    public decimal TotalFactures { get; set; }
}

