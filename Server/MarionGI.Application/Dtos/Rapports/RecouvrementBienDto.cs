namespace MarionGI.Application.Dtos.Rapports;

public class RecouvrementBienDto
{
    public Guid BienImmobilierId { get; set; }
    public string ReferenceBien { get; set; } = string.Empty;
    public string NomBien { get; set; } = string.Empty;

    public int NombreEcheances { get; set; }

    public decimal TotalExigible { get; set; }
    public decimal TotalEncaisse { get; set; }
    public decimal ResteARecouvrer { get; set; }
    public decimal TauxRecouvrement { get; set; }

    public int NombreEcheancesEnRetard { get; set; }
}