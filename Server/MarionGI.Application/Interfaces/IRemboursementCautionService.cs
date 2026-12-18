using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;
using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRemboursementCautionService
{
    Task<RemboursementCaution> EnregistrerRemboursementAsync(
        RemboursementCautionRequest request,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<RemboursementCautionDto>> ObtenirRemboursementsAsync(
    Guid contratId,
    Guid societeId,
    CancellationToken cancellationToken = default);
}
