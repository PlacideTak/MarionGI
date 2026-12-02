using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportRentabiliteService
{
    Task<RapportRentabiliteDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);
}
