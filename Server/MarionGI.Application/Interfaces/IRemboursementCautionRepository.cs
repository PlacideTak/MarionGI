using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRemboursementCautionRepository
{
    Task<decimal> GetTotalRembourseAsync(
        Guid contratId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RemboursementCaution remboursement,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);

    Task<List<RemboursementCaution>> GetByContratAsync(
    Guid contratId,
    CancellationToken cancellationToken = default);
}
