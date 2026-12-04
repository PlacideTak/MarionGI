using MarionGI.Domain.Entities;

public interface IRapportOccupationVacanceRepository
{
    // ============================================================
    // BIENS IMMOBILIERS
    // ============================================================

    Task<List<BienImmobilier>> GetBiensBySocieteAsync(
        Guid societeId,
        Guid? bienImmobilierId = null,
        CancellationToken cancellationToken = default);

    // ============================================================
    // UNITÉS LOCATIVES
    // ============================================================

    Task<List<UniteLocative>> GetUnitesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default);

    // ============================================================
    // CONTRATS COUVRANT LA PÉRIODE
    // ============================================================

    Task<List<Contrat>> GetContratsByUnitesEtPeriodeAsync(
        List<Guid> unitesIds,
        DateTime dateDebut,
        DateTime dateFinExclusive,
        CancellationToken cancellationToken = default);

    // ============================================================
    // HISTORIQUES DES STATUTS
    // ============================================================

    Task<List<HistoriqueStatutUniteLocative>>
        GetHistoriquesStatutsByUnitesAsync(
            List<Guid> unitesIds,
            DateTime dateFinExclusive,
            CancellationToken cancellationToken = default);

    Task<List<Contrat>> GetContratsAnterieursAsync(
    List<Guid> unitesIds,
    DateTime dateDebut,
    CancellationToken cancellationToken = default);
}
