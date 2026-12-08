namespace MarionGI.Application.Dtos.Rapports;

public class SyntheseRecouvrementDto
{
    public int NombreEcheances { get; set; }
    public int NombreEcheancesReglees { get; set; }
    public int NombreEcheancesPartiellementReglees { get; set; }
    public int NombreEcheancesImpayees { get; set; }

    public decimal TotalLoyersExigibles { get; set; }
    public decimal TotalChargesExigibles { get; set; }
    public decimal TotalExigible { get; set; }

    public decimal TotalLoyersEncaisses { get; set; }
    public decimal TotalChargesEncaissees { get; set; }
    public decimal TotalEncaisse { get; set; }

    public decimal TotalResteARecouvrer { get; set; }
    public decimal TauxRecouvrement { get; set; }

    public decimal TotalEnRetard { get; set; }
    public int NombreEcheancesEnRetard { get; set; }
}