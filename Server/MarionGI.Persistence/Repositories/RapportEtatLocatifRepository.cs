using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Infrastructure.Repositories.Rapports;

public class RapportEtatLocatifRepository : IRapportEtatLocatifRepository
{
    private readonly MarionDbContext _context;

    public RapportEtatLocatifRepository(MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // RÉCUPÉRER LES BIENS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<BienImmobilier>> GetBiensBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.BiensImmobiliers
            .AsNoTracking()
            .Where(b =>
                !b.EstSupprime &&
                b.SocieteId == societeId)
            .OrderBy(b => b.Nom)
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
            .OrderBy(u => u.Reference)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES CONTRATS COUVRANT LA DATE DU RAPPORT
    // ============================================================

    public async Task<List<Contrat>> GetContratsCouvrantDateAsync(
        List<Guid> unitesIds,
        DateTime dateRapport,
        CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        var date = dateRapport.Date;
        var lendemain = date.AddDays(1);

        return await _context.Contrats
            .AsNoTracking()
            .Include(c => c.Locataire)
            .Where(c =>
                !c.EstSupprime &&
                unitesIds.Contains(c.UniteLocativeId) &&
                c.DateDebut < lendemain &&
                c.DateFin >= date &&
                (
                    !c.DateResiliation.HasValue ||
                    c.DateResiliation.Value >= lendemain
                ))
            .OrderBy(c => c.DateDebut)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER L'HISTORIQUE DES STATUTS JUSQU'À LA DATE
    // ============================================================

    public async Task<List<HistoriqueStatutUniteLocative>>
        GetHistoriquesStatutsAsync(
            List<Guid> unitesIds,
            DateTime dateRapport,
            CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        var lendemain = dateRapport.Date.AddDays(1);

        return await _context.HistoriquesStatutsUnitesLocatives
            .AsNoTracking()
            .Where(h =>
                !h.EstSupprime &&
                unitesIds.Contains(h.UniteLocativeId) &&
                h.DateChangement < lendemain)
            .OrderBy(h => h.DateChangement)
            .ToListAsync(cancellationToken);
    }
}
