using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Infrastructure.Repositories;

public class RapportPatrimoineRepository
    : IRapportPatrimoineRepository
{
    private readonly MarionDbContext _context;

    public RapportPatrimoineRepository(MarionDbContext context)
    {
        _context = context;
    }

    public async Task<List<BienImmobilier>>
        GetBiensAvecUnitesEtContratsAsync(
            Guid societeId,
            CancellationToken cancellationToken = default)
    {
        return await _context.BiensImmobiliers
            .AsNoTracking()
            .Where(b => b.SocieteId == societeId)
            .Include(b => b.UnitesLocatives)
                .ThenInclude(u => u.Contrats)
                    .ThenInclude(c => c.Locataire)
            .AsSplitQuery()
            .OrderBy(b => b.Nom)
            .ToListAsync(cancellationToken);
    }
}
