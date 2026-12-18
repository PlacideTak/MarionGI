using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class CautionContratRepository : ICautionContratRepository
{
    private readonly MarionDbContext _context;

    public CautionContratRepository(MarionDbContext context)
    {
        _context = context;
    }

    public async Task VerrouillerContratAsync(
        Guid contratId,
        CancellationToken cancellationToken = default)
    {
        var id = await _context.Contrats
            .FromSqlInterpolated($@"
            SELECT *
            FROM [Contrats] WITH (UPDLOCK, HOLDLOCK)
            WHERE [Id] = {contratId}
              AND [EstSupprime] = 0")
            .AsNoTracking()
            .Select(c => c.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (id == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Le contrat est introuvable ou supprimé.");
        }
    }


    public async Task<Contrat?> GetContratAsync(
        Guid contratId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Contrats
            .AsNoTracking()
            .Include(c => c.UniteLocative)
                .ThenInclude(u => u.BienImmobilier)
            .FirstOrDefaultAsync(
                c =>
                    c.Id == contratId &&
                    !c.EstSupprime &&
                    !c.UniteLocative.EstSupprime &&
                    !c.UniteLocative.BienImmobilier.EstSupprime &&
                    c.UniteLocative.BienImmobilier.SocieteId == societeId,
                cancellationToken);
    }


    public async Task<decimal> GetCautionEncaisseeAsync(
        Guid contratId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Paiements
            .Where(p =>
                p.ContratId == contratId &&
                p.TypePaiement == TypePaiement.Caution &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                !p.EstSupprime)
            .SumAsync(
                p => (decimal?)p.Montant,
                cancellationToken) ?? 0m;
    }
}
