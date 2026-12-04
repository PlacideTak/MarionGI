namespace MarionGI.Application.Dtos.Rapports;

public class EvolutionMensuelleChargesDto
{
    public int Annee { get; set; }

    public int Mois { get; set; }

    public string LibelleMois { get; set; } = string.Empty;

    public decimal MontantTotal { get; set; }

    public decimal MontantPaye { get; set; }

    public decimal MontantImpaye { get; set; }
}