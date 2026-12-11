namespace MarionGI.Application.Dtos.Rapports;

public class BienPatrimoineDto
{
    public Guid BienId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string Nom { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string Adresse { get; set; } = string.Empty;

    public string Ville { get; set; } = string.Empty;

    public string Quartier { get; set; } = string.Empty;

    public decimal Superficie { get; set; }

    public int NombreUnites { get; set; }

    public int NombreLouees { get; set; }

    public int NombreDisponibles { get; set; }

    public int NombreReservees { get; set; }

    public int NombreEnTravaux { get; set; }

    public decimal TauxOccupation { get; set; }

    public decimal TotalLoyersMensuels { get; set; }

    public decimal TotalChargesMensuelles { get; set; }

    public decimal TotalCautions { get; set; }
    public decimal TotalLoyersPotentiels { get; set; }
    public decimal TotalChargesPotentielles { get; set; }
    public List<UnitePatrimoineDto> Unites { get; set; } = [];
}

