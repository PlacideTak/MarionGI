namespace MarionGI.Application.Dtos.Rapports;

public class RapportPatrimoineDto
{
    public DateTime DateReference { get; set; }

    public SynthesePatrimoineDto Synthese { get; set; } = new();

    public List<BienPatrimoineDto> Biens { get; set; } = [];
}
