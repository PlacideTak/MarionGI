using MarionGI.Application.Dtos.Rapports;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportResultatFiscalService
{
    Task<RapportResultatFiscalDto> GenererRapportAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);
}
