namespace MarionGI.Application.Dtos.Rapports;

public class SynthesePatrimoineDto
{
    public int NombreBiens { get; set; }

    public int NombreUnites { get; set; }

    public int NombreLouees { get; set; }

    public int NombreDisponibles { get; set; }

    public int NombreReservees { get; set; }

    public int NombreEnTravaux { get; set; }

    public int NombreSansHistorique { get; set; }

    public int NombreContratsActifs { get; set; }

    public int NombreContratsExpires { get; set; }

    public int NombreContratsResilies { get; set; }
    public int NombreContratsEnAttente { get; set; }
    public decimal TauxOccupation { get; set; }

    public decimal TotalLoyersMensuels { get; set; }

    public decimal TotalChargesMensuelles { get; set; }

    public decimal TotalCautions { get; set; }

    public decimal TotalLoyersPotentiels { get; set; }
    public decimal TotalChargesPotentielles { get; set; }
}

