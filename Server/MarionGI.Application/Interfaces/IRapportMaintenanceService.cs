using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportMaintenanceService
{
    Task<RapportMaintenanceDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);
}

