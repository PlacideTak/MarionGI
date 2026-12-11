using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportPatrimoineRepository
{
    Task<List<BienImmobilier>> GetBiensAvecUnitesEtContratsAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);
}
