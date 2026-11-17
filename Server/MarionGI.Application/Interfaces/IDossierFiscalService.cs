using MarionGI.Application.Dtos;

namespace MarionGI.Application.Interfaces;

public interface IDossierFiscalService
{
    Task<DossierFiscalDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<DossierFiscalDetailDto?> GetDetailAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<DossierFiscalDto>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<DossierFiscalDto> GetOrCreateAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default);

    Task<DossierFiscalDto> ModifierStatutAsync(
        Guid dossierFiscalId,
        ModifierStatutDossierFiscalRequest request,
        CancellationToken cancellationToken = default);
}
