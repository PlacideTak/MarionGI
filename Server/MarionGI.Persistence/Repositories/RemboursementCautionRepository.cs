using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace MarionGI.Persistence.Repositories;

public class RemboursementCautionRepository : IRemboursementCautionRepository
{
    private readonly MarionDbContext _context;

    public RemboursementCautionRepository(MarionDbContext context)
    {
        _context = context;
    }

    public async Task<decimal> GetTotalRembourseAsync(
        Guid contratId,
        CancellationToken cancellationToken = default)
    {
        return await _context.RemboursementsCaution
            .Where(r =>
                r.ContratId == contratId &&
                !r.EstSupprime)
            .SumAsync(
                r => (decimal?)r.MontantRembourse,
                cancellationToken) ?? 0m;
    }

    public async Task<List<RemboursementCaution>> GetByContratAsync(
    Guid contratId,
    CancellationToken cancellationToken = default)
    {
        return await _context.RemboursementsCaution
            .AsNoTracking()
            .Where(r =>
                r.ContratId == contratId &&
                !r.EstSupprime)
            .OrderByDescending(r => r.DateRemboursement)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        RemboursementCaution remboursement,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(remboursement);

        await _context.RemboursementsCaution.AddAsync(
            remboursement,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var resultat = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return resultat;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch
            {
                // Ne pas masquer l'exception initiale.
            }

            throw;
        }
    }
}
