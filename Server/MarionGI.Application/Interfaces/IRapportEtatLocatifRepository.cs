using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportEtatLocatifRepository
{
    Task<List<BienImmobilier>> GetBiensBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<UniteLocative>> GetUnitesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default);

    Task<List<Contrat>> GetContratsCouvrantDateAsync(
        List<Guid> unitesIds,
        DateTime dateRapport,
        CancellationToken cancellationToken = default);

    Task<List<HistoriqueStatutUniteLocative>> GetHistoriquesStatutsAsync(
        List<Guid> unitesIds,
        DateTime dateRapport,
        CancellationToken cancellationToken = default);
}
