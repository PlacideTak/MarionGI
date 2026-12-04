using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces;

public interface IRapportOccupationVacanceService
{
    Task<RapportOccupationVacanceDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        Guid? bienImmobilierId = null,
        CancellationToken cancellationToken = default);
}