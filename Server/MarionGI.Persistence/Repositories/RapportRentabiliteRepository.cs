using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories;

public class RapportRentabiliteRepository : IRapportRentabiliteRepository
{
    private readonly MarionDbContext _context;

    public RapportRentabiliteRepository(MarionDbContext context)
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
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // IDENTIFIER LES UNITÉS OCCUPÉES SUR LA PÉRIODE
    // ============================================================

    public async Task<List<Guid>> GetUnitesOccupeesAsync(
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
                c.DateDebut < dateFinExclusive &&
                c.DateFin >= dateDebut)
            .Select(c => c.UniteLocativeId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES PAIEMENTS CONFIRMÉS
    // ============================================================

    public async Task<List<Paiement>> GetPaiementsConfirmesAsync(
        List<Guid> unitesIds,
        DateTime dateDebut,
        DateTime dateFinExclusive,
        CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        return await _context.Paiements
            .AsNoTracking()
            .Include(p => p.Contrat)
                .ThenInclude(c => c.UniteLocative)
            .Where(p =>
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                p.DatePaiement >= dateDebut &&
                p.DatePaiement < dateFinExclusive &&
                p.Contrat != null &&
                !p.Contrat.EstSupprime &&
                unitesIds.Contains(p.Contrat.UniteLocativeId))
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES DÉPENSES DES BIENS
    // ============================================================

    public async Task<List<ChargeBien>> GetChargesByBiensAsync(
        List<Guid> biensIds,
        CancellationToken cancellationToken = default)
    {
        if (biensIds.Count == 0)
            return [];

        return await _context.ChargesBiens
            .AsNoTracking()
            .Where(c =>
                !c.EstSupprime &&
                biensIds.Contains(c.BienImmobilierId))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetUnitesOccupeesALaDateAsync(
    List<Guid> unitesIds,
    DateTime dateReference,
    CancellationToken cancellationToken = default)
    {
        if (unitesIds.Count == 0)
            return [];

        var date = dateReference.Date;

        return await _context.Contrats
            .AsNoTracking()
            .Where(c =>
                !c.EstSupprime &&
                c.Statut == StatutContrat.Actif &&
                unitesIds.Contains(c.UniteLocativeId) &&
                c.DateDebut < date.AddDays(1) &&
                c.DateFin >= date)
            .Select(c => c.UniteLocativeId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
