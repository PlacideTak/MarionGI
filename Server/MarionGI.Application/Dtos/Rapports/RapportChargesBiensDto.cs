namespace MarionGI.Application.Dtos.Rapports;

public class RapportChargesBiensDto
{
    public DateTime DateDebut { get; set; }

    public DateTime DateFin { get; set; }

    public SyntheseChargesBiensDto Synthese { get; set; } = new();

    public List<RepartitionCategorieChargeDto> RepartitionCategories { get; set; } = [];

    public List<EvolutionMensuelleChargesDto> EvolutionMensuelle { get; set; } = [];

    public List<ComparaisonChargesBienDto> ComparaisonBiens { get; set; } = [];

    public List<DetailChargeBienDto> Depenses { get; set; } = [];
}