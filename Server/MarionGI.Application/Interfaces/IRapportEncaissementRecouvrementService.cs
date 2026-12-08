using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces;

public interface IRapportEncaissementRecouvrementService
{
    Task<RapportEncaissementRecouvrementDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);
}
