using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IReglementFiscalRepository
{
    Task<ReglementFiscal?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscal?> GetByIdWithDeclarationAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<ReglementFiscal>> GetByDeclarationAsync(
        Guid declarationFiscaleId,
        CancellationToken cancellationToken = default);

    Task<List<ReglementFiscal>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<ReglementFiscal>> GetBySocieteAndPeriodAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalConfirmeByDeclarationAsync(
        Guid declarationFiscaleId,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscal> AddAsync(
        ReglementFiscal reglement,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ReglementFiscal reglement,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid declarationFiscaleId,
        string referencePaiement,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<T> ExecuteInTransactionAsync<T>(
    Func<CancellationToken, Task<T>> operation,
    CancellationToken cancellationToken = default);
}