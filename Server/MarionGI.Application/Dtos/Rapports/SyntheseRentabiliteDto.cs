namespace MarionGI.Application.Dtos.Rapports;

public class SyntheseRentabiliteDto
{
    public decimal TotalLoyersEncaisse { get; set; }

    public decimal TotalChargesLocativesEncaisse { get; set; }

    public decimal TotalCautionsEncaisse { get; set; }

    public decimal TotalAutresEncaissements { get; set; }

    public decimal TotalDepensesEngagees { get; set; }

    public decimal TotalDepensesPayees { get; set; }

    public decimal TotalFraisTransaction { get; set; }

    public decimal ResultatNetOperationnel { get; set; }

    public int NombreBiens { get; set; }

    public int NombreUnites { get; set; }

    public int NombreUnitesOccupees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public decimal TauxOccupation { get; set; }

    public decimal ResultatOperationnelTresorerie { get; set; }

    public decimal ResultatOperationnelEngage { get; set; }
}
