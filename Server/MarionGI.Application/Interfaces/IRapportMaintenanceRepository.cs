using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportMaintenanceRepository
{
    Task<List<TicketIncident>> ObtenirIncidentsAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);
}
