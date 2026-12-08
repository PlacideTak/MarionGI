using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Persistence.Repositories.Rapports;

public class RapportEncaissementRecouvrementRepository
    : IRapportEncaissementRecouvrementRepository
{
    private readonly MarionDbContext _context;

    public RapportEncaissementRecouvrementRepository(
        MarionDbContext context)
    {
        _context = context;
    }

    public async Task<List<Contrat>> ObtenirContratsAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        return await _context.Contrats
            .AsNoTracking()
            .Include(c => c.Locataire)
            .Include(c => c.UniteLocative)
                .ThenInclude(u => u.BienImmobilier)
            .Where(c =>
                c.UniteLocative.BienImmobilier.SocieteId == societeId &&
                c.Statut != StatutContrat.EnAttente &&
                c.DateDebut < dateFin &&
                c.DateFin >= dateDebut)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Paiement>> ObtenirPaiementsConfirmesAsync(
        List<Guid> contratIds,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        if (contratIds.Count == 0)
            return [];
        return await _context.Paiements
            .AsNoTracking()
            .Where(p =>
                !p.EstSupprime &&
                contratIds.Contains(p.ContratId) &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                p.MoisLoyer.HasValue &&
                p.MoisLoyer.Value >= dateDebut &&
                p.MoisLoyer.Value < dateFin &&
                (
                    p.TypePaiement == TypePaiement.Loyer ||
                    p.TypePaiement == TypePaiement.ChargesLocatives
                ))
            .ToListAsync(cancellationToken);
    }
}
