using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class DeclarationFiscaleRepository : IDeclarationFiscaleRepository
{
    private readonly MarionDbContext _context;

    public DeclarationFiscaleRepository(MarionDbContext context)
    {
        _context = context;
    }

    public async Task<DeclarationFiscale?> GetByIdForVerificationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DeclarationsFiscales
            .Include(d => d.DossierFiscal)
            .FirstOrDefaultAsync(
                d => d.Id == declarationId
                     && d.SocieteId == societeId
                     && !d.EstSupprime,
                cancellationToken);
    }

    public async Task<List<DeclarationFiscale>> GetByDossierAsync(
        Guid dossierFiscalId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DeclarationsFiscales
            .Where(d => d.DossierFiscalId == dossierFiscalId
                        && !d.EstSupprime)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
