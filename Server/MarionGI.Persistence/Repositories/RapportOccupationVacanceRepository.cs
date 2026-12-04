using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class RapportOccupationVacanceRepository
    : IRapportOccupationVacanceRepository
{
    private readonly MarionDbContext _context;

    public RapportOccupationVacanceRepository(
        MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // RÉCUPÉRER LES BIENS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<BienImmobilier>> GetBiensBySocieteAsync(
        Guid societeId,
        Guid? bienImmobilierId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BiensImmobiliers
            .AsNoTracking()
            .Where(b =>
                !b.EstSupprime &&
                b.SocieteId == societeId);

        if (bienImmobilierId.HasValue)
        {
            query = query.Where(b =>
                b.Id == bienImmobilierId.Value);
        }

        return await query
            .OrderBy(b => b.Nom)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Contrat>> GetContratsAnterieursAsync(
    List<Guid> unitesIds,
    DateTime dateDebut,
    CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        return await _context.Contrats
            .AsNoTracking()
            .Where(c =>
                !c.EstSupprime &&
                c.Statut != StatutContrat.EnAttente &&
                unitesIds.Contains(c.UniteLocativeId) &&
                c.DateDebut < dateDebut)
            .OrderByDescending(c => c.DateDebut)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES UNITÉS DES BIENS
    // ============================================================

    public async Task<List<UniteLocative>> GetUnitesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default)
    {
        if (biensIds.Count == 0)
            return [];

        return await _context.UnitesLocatives
            .AsNoTracking()
            .Where(u =>
                !u.EstSupprime &&
                biensIds.Contains(u.BienImmobilierId))
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES CONTRATS COUVRANT LA PÉRIODE
    // ============================================================

    public async Task<List<Contrat>>
        GetContratsByUnitesEtPeriodeAsync(
            List<Guid> unitesIds,
            DateTime dateDebut,
            DateTime dateFinExclusive,
            CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        return await _context.Contrats
            .AsNoTracking()
            .Where(c =>
                !c.EstSupprime &&
                c.Statut != StatutContrat.EnAttente &&
                unitesIds.Contains(c.UniteLocativeId) &&

                // Le contrat a commencé avant la fin de la période.
                c.DateDebut < dateFinExclusive &&

                // Le contrat n'était pas terminé avant le début.
                c.DateFin >= dateDebut &&

                // Une résiliation antérieure exclut le contrat.
                (!c.DateResiliation.HasValue ||
                 c.DateResiliation.Value >= dateDebut))
            .OrderBy(c => c.DateDebut)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES HISTORIQUES DE STATUTS
    // ============================================================

    public async Task<List<HistoriqueStatutUniteLocative>>
        GetHistoriquesStatutsByUnitesAsync(
            List<Guid> unitesIds,
            DateTime dateFinExclusive,
            CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        return await _context.HistoriquesStatutsUnitesLocatives
            .AsNoTracking()
            .Where(h =>
                !h.EstSupprime &&
                unitesIds.Contains(h.UniteLocativeId) &&
                h.DateChangement < dateFinExclusive)
            .OrderBy(h => h.DateChangement)
            .ToListAsync(cancellationToken);
    }
}
