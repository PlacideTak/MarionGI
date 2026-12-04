namespace MarionGI.Application.Dtos.Rapports;

public class SyntheseChargesBiensDto
{
    public decimal TotalDepenses { get; set; }

    public decimal TotalDepensesPayees { get; set; }

    public decimal TotalDepensesImpayees { get; set; }

    public int NombreDepenses { get; set; }

    public int NombreDepensesPayees { get; set; }

    public int NombreDepensesImpayees { get; set; }
}