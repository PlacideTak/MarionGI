using MarionGI.Application.Dtos;

namespace MarionGI.Application.Interfaces;

public interface ICautionContratService
{
    Task<CautionContratDto> ObtenirSituationCautionAsync(
        Guid contratId,
        Guid societeId,
        CancellationToken cancellationToken = default);
}
