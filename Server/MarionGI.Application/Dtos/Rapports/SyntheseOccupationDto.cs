namespace MarionGI.Application.Dtos.Rapports;

public class SyntheseOccupationDto
{
    public int NombreTotalUnites { get; set; }

    public int NombreUnitesLouees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesReservees { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public int NombreUnitesExploitables { get; set; }

    public decimal TauxOccupationActuel { get; set; }

    public decimal TauxVacanceActuel { get; set; }

    public decimal TauxOccupationMoyenPeriode { get; set; }

    public decimal PotentielLocatifMensuel { get; set; }
}