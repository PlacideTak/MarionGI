namespace MarionGI.Application.Dtos.Rapports;

public class RentabiliteBienDto
{
    public Guid BienImmobilierId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string Nom { get; set; } = string.Empty;

    public string Ville { get; set; } = string.Empty;

    public string Quartier { get; set; } = string.Empty;

    public decimal TotalLoyersEncaisse { get; set; }

    public decimal TotalChargesLocativesEncaisse { get; set; }

    public decimal TotalCautionsEncaisse { get; set; }

    public decimal TotalAutresEncaissements { get; set; }

    public decimal TotalDepensesEngagees { get; set; }

    public decimal TotalDepensesPayees { get; set; }

    public decimal TotalFraisTransaction { get; set; }

    public decimal ResultatNetOperationnel { get; set; }

    public decimal? ValeurAcquisition { get; set; }

    public decimal? ValeurEstimee { get; set; }

    public decimal? RendementSurAcquisition { get; set; }

    public decimal? RendementSurValeurEstimee { get; set; }

    public int NombreUnites { get; set; }

    public int NombreUnitesOccupees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public decimal TauxOccupation { get; set; }

    public decimal ResultatOperationnelTresorerie { get; set; }

    public decimal ResultatOperationnelEngage { get; set; }

    public ICollection<VentilationChargeRentabiliteDto> VentilationCharges { get; set; }
        = new List<VentilationChargeRentabiliteDto>();
}