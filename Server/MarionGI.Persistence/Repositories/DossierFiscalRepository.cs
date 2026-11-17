using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class DossierFiscalRepository : IDossierFiscalRepository
{
    private readonly MarionDbContext _context;

    public DossierFiscalRepository(MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // RÉCUPÉRER UN DOSSIER PAR SON IDENTIFIANT
    // ============================================================

    public async Task<DossierFiscal?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.DossiersFiscaux
            .Include(d => d.Societe)
            .Include(d => d.DeclarationsFiscales)
            .FirstOrDefaultAsync(
                d => d.Id == id,
                cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER UN DOSSIER AVEC SES DÉCLARATIONS
    // ============================================================

    public async Task<DossierFiscal?> GetByIdWithDeclarationsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.DossiersFiscaux
            .AsNoTracking()
            .Include(d => d.Societe)
            .Include(d => d.DeclarationsFiscales)
                .ThenInclude(f => f.BienImmobilier)
            .FirstOrDefaultAsync(
                d => d.Id == id,
                cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER UN DOSSIER PAR SOCIÉTÉ ET ANNÉE
    // ============================================================

    public async Task<DossierFiscal?> GetBySocieteAndAnneeAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default)
    {
        return await _context.DossiersFiscaux
            .Include(d => d.Societe)
            .Include(d => d.DeclarationsFiscales)
            .FirstOrDefaultAsync(
                d =>
                    d.SocieteId == societeId &&
                    d.AnneeFiscale == anneeFiscale,
                cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES DOSSIERS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<DossierFiscal>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.DossiersFiscaux
            .AsNoTracking()
            .Include(d => d.Societe)
            .Include(d => d.DeclarationsFiscales)
            .Where(d => d.SocieteId == societeId)
            .OrderByDescending(d => d.AnneeFiscale)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // AJOUTER UN DOSSIER FISCAL
    // ============================================================

    public async Task<DossierFiscal> AddAsync(
        DossierFiscal dossier,
        CancellationToken cancellationToken = default)
    {
        await _context.DossiersFiscaux.AddAsync(
            dossier,
            cancellationToken);

        return dossier;
    }

    // ============================================================
    // MODIFIER UN DOSSIER FISCAL
    // ============================================================

    public Task UpdateAsync(
        DossierFiscal dossier,
        CancellationToken cancellationToken = default)
    {
        _context.DossiersFiscaux.Update(dossier);

        return Task.CompletedTask;
    }

    // ============================================================
    // VÉRIFIER L'EXISTENCE D'UN DOSSIER
    // ============================================================

    public async Task<bool> ExistsAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default)
    {
        return await _context.DossiersFiscaux
            .AnyAsync(
                d =>
                    d.SocieteId == societeId &&
                    d.AnneeFiscale == anneeFiscale,
                cancellationToken);
    }

    // ============================================================
    // ENREGISTRER LES MODIFICATIONS
    // ============================================================

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
