namespace MarionGI.Application.Dtos.Rapports;

public class RepartitionCategorieChargeDto
{
    public string Categorie { get; set; } = string.Empty;

    public decimal MontantTotal { get; set; }

    public int NombreDepenses { get; set; }

    public decimal Pourcentage { get; set; }
}