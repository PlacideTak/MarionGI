using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRapportRentabiliteRepository
{
    Task<List<BienImmobilier>> GetBiensBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<UniteLocative>> GetUnitesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetUnitesOccupeesAsync(
        List<Guid> unitesIds,
        DateTime dateDebut,
        DateTime dateFinExclusive,
        CancellationToken cancellationToken = default);

    Task<List<Paiement>> GetPaiementsConfirmesAsync(
        List<Guid> unitesIds,
        DateTime dateDebut,
        DateTime dateFinExclusive,
        CancellationToken cancellationToken = default);

    Task<List<ChargeBien>> GetChargesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default);

    Task<List<Guid>> GetUnitesOccupeesALaDateAsync(
    List<Guid> unitesIds,
    DateTime dateReference,
    CancellationToken cancellationToken = default);
}