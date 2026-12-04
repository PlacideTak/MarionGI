namespace MarionGI.Application.Dtos.Rapports;
// ============================================================
// OCCUPATION PAR IMMEUBLE
// ============================================================

public class OccupationBienDto
{
    public Guid BienImmobilierId { get; set; }

    public string ReferenceBien { get; set; } = string.Empty;

    public string NomBien { get; set; } = string.Empty;

    public int NombreTotalUnites { get; set; }

    public int NombreUnitesLouees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesReservees { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public decimal TauxOccupation { get; set; }

    public decimal PotentielLocatifMensuel { get; set; }
}

