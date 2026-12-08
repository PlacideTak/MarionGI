namespace MarionGI.Application.Dtos.Rapports;

public class EvolutionRecouvrementMensuelDto
{
    public int Annee { get; set; }
    public int Mois { get; set; }
    public string Libelle { get; set; } = string.Empty;

    public decimal TotalExigible { get; set; }
    public decimal TotalEncaisse { get; set; }
    public decimal ResteARecouvrer { get; set; }

    public decimal TauxRecouvrement { get; set; }
}