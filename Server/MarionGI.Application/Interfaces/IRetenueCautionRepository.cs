using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRetenueCautionRepository
{
    Task<decimal> GetTotalRetenuAsync(
        Guid contratId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RetenueCaution retenue,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);

    Task<List<RetenueCaution>> GetByContratAsync(
    Guid contratId,
    CancellationToken cancellationToken = default);
}
