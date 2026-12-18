using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;
using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRetenueCautionService
{
    Task<RetenueCaution> EnregistrerRetenueAsync(
        RetenueCautionRequest request,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<RetenueCautionDto>> ObtenirRetenuesAsync(
    Guid contratId,
    Guid societeId,
    CancellationToken cancellationToken = default);
}
