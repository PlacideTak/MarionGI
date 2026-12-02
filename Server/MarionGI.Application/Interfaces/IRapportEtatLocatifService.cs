using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportEtatLocatifService
{
    Task<RapportEtatLocatifDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateRapport,
        CancellationToken cancellationToken = default);
}