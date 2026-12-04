namespace MarionGI.Application.Dtos.Rapports;
// ============================================================
// RAPPORT PRINCIPAL
// ============================================================

public class RapportOccupationVacanceDto
{
    public DateTime DateDebut { get; set; }

    public DateTime DateFin { get; set; }

    public DateTime DateGeneration { get; set; }

    public Guid? BienImmobilierId { get; set; }

    public SyntheseOccupationDto Synthese { get; set; }
        = new();

    public ICollection<RepartitionOccupationDto> RepartitionStatuts
    { get; set; } = new List<RepartitionOccupationDto>();

    public ICollection<EvolutionOccupationMensuelleDto> EvolutionMensuelle
    { get; set; } = new List<EvolutionOccupationMensuelleDto>();

    public ICollection<OccupationBienDto> Biens
    { get; set; } = new List<OccupationBienDto>();

    public ICollection<UniteVacanteDto> UnitesVacantes
    { get; set; } = new List<UniteVacanteDto>();
}