namespace MarionGI.Application.Dtos.Rapports;

public class RapportRentabiliteDto
{
    public DateTime DateDebut { get; set; }

    public DateTime DateFin { get; set; }

    public SyntheseRentabiliteDto Synthese { get; set; }
        = new();

    public ICollection<RentabiliteBienDto> Biens { get; set; }
        = new List<RentabiliteBienDto>();
}