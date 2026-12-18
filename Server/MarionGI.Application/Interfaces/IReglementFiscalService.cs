using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;

namespace MarionGI.Application.Interfaces;

public interface IReglementFiscalService
{
    Task<ReglementFiscalDto?> GetByIdAsync(
        Guid id,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<ReglementFiscalDto>> GetByDeclarationAsync(
        Guid declarationFiscaleId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<ReglementFiscalDto>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscalDto> EnregistrerAsync(
        Guid societeId,
        CreerReglementFiscalRequest request,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscalDto> ConfirmerAsync(
        Guid reglementId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscalDto> RejeterAsync(
        Guid reglementId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default);

    Task<ReglementFiscalDto> AnnulerAsync(
        Guid reglementId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetSoldeRestantAsync(
        Guid declarationFiscaleId,
        Guid societeId,
        CancellationToken cancellationToken = default);
}