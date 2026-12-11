using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportPatrimoineService
{
    Task<RapportPatrimoineDto> GenererRapportAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);
}
