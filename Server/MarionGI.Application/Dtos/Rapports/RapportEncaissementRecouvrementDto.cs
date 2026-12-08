namespace MarionGI.Application.Dtos.Rapports;

public class RapportEncaissementRecouvrementDto
{
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }
    public DateTime DateGeneration { get; set; }

    public SyntheseRecouvrementDto Synthese { get; set; } = new();

    public List<RecouvrementBienDto> Biens { get; set; } = [];

    public List<EvolutionRecouvrementMensuelDto> EvolutionMensuelle { get; set; } = [];

    public List<EcheanceRecouvrementDto> Echeances { get; set; } = [];
}