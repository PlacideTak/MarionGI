namespace MarionGI.Application.Dtos.Rapports;

public class IndicateursOccupationDto
{
    public int NombreUnites { get; set; }

    public int NombreUnitesOccupees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesReservees { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public decimal TauxOccupation { get; set; }
}