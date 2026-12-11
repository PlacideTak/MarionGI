using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories.Rapports;

public class RapportMaintenanceRepository
    : IRapportMaintenanceRepository
{
    private readonly MarionDbContext _context;

    public RapportMaintenanceRepository(MarionDbContext context)
    {
        _context = context;
    }

    public async Task<List<TicketIncident>> ObtenirIncidentsAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est invalide.",
                nameof(societeId));

        if (dateDebut.Date > dateFin.Date)
            throw new ArgumentException(
                "La date de début doit être antérieure à la date de fin.");

        DateTime debut = dateDebut.Date;
        DateTime finExclusive = dateFin.Date.AddDays(1);

        return await _context.TicketsIncidents
            .AsNoTracking()
            .Where(t =>
                t.BienImmobilier.SocieteId == societeId &&
                t.DateIncident >= debut &&
                t.DateIncident < finExclusive)
            .Include(t => t.BienImmobilier)
            .Include(t => t.Intervenants)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }
}
