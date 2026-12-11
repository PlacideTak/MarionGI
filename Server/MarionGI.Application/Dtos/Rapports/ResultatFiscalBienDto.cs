namespace MarionGI.Application.Dtos.Rapports;

public class ResultatFiscalBienDto
{
    public int BienImmobilierId { get; set; }

    public string ReferenceBien { get; set; } = string.Empty;

    public string NomBien { get; set; } = string.Empty;

    public decimal RevenusBruts { get; set; }

    public decimal ChargesEngagees { get; set; }

    public decimal ChargesDeductibles { get; set; }

    public decimal RevenuNetFoncier { get; set; }

    public decimal TaxeProprieteFonciere { get; set; }

    public decimal ResultatNetAvantFiscalite { get; set; }

    public decimal ResultatNetApresFiscalite { get; set; }
}
