using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IDossierFiscalRepository
{
    Task<DossierFiscal?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<DossierFiscal?> GetByIdWithDeclarationsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<DossierFiscal?> GetBySocieteAndAnneeAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default);

    Task<List<DossierFiscal>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<DossierFiscal> AddAsync(
        DossierFiscal dossier,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        DossierFiscal dossier,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
