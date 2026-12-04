namespace MarionGI.Application.Dtos.Rapports;

public class ComparaisonChargesBienDto
{
    public Guid BienImmobilierId { get; set; }

    public string ReferenceBien { get; set; } = string.Empty;

    public string NomBien { get; set; } = string.Empty;

    public decimal MontantTotal { get; set; }

    public decimal MontantPaye { get; set; }

    public decimal MontantImpaye { get; set; }

    public int NombreDepenses { get; set; }
}