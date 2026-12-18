using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace MarionGI.Persistence.Repositories;

public class ReglementFiscalRepository : IReglementFiscalRepository
{
    private readonly MarionDbContext _context;

    public ReglementFiscalRepository(MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // RÉCUPÉRER UN RÈGLEMENT PAR SON IDENTIFIANT
    // ============================================================

    public async Task<ReglementFiscal?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReglementsFiscaux
            .Include(r => r.DeclarationFiscale)
            .FirstOrDefaultAsync(
                r => r.Id == id &&
                     !r.EstSupprime &&
                     !r.DeclarationFiscale.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER UN RÈGLEMENT AVEC SA DÉCLARATION
    // ============================================================

    public async Task<ReglementFiscal?> GetByIdWithDeclarationAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReglementsFiscaux
            .AsNoTracking()
            .Include(r => r.DeclarationFiscale)
                .ThenInclude(d => d.Societe)
            .FirstOrDefaultAsync(
                r =>
                    r.Id == id &&
                    !r.EstSupprime &&
                    !r.DeclarationFiscale.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE DÉCLARATION
    // ============================================================

    public async Task<List<ReglementFiscal>> GetByDeclarationAsync(
        Guid declarationFiscaleId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReglementsFiscaux
            .AsNoTracking()
            .Include(r => r.DeclarationFiscale)
            .Where(r =>
                r.DeclarationFiscaleId == declarationFiscaleId &&
                !r.EstSupprime &&
                !r.DeclarationFiscale.EstSupprime)
            .OrderByDescending(r => r.DatePaiement)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<ReglementFiscal>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReglementsFiscaux
            .AsNoTracking()
            .Include(r => r.DeclarationFiscale)
            .Where(r =>
                !r.EstSupprime &&
                !r.DeclarationFiscale.EstSupprime &&
                r.DeclarationFiscale.SocieteId == societeId)
            .OrderByDescending(r => r.DatePaiement)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE SOCIÉTÉ SUR UNE PÉRIODE
    // ============================================================

    public async Task<List<ReglementFiscal>> GetBySocieteAndPeriodAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default)
    {
        var debut = dateDebut.Date;
        var dateFinExclusive = dateFin.Date.AddDays(1);

        return await _context.ReglementsFiscaux
            .AsNoTracking()
            .Include(r => r.DeclarationFiscale)
            .Where(r =>
                !r.EstSupprime &&
                !r.DeclarationFiscale.EstSupprime &&
                r.DeclarationFiscale.SocieteId == societeId &&
                r.DatePaiement >= debut &&
                r.DatePaiement < dateFinExclusive)
            .OrderBy(r => r.DatePaiement)
            .ToListAsync(cancellationToken);
    }

    // ============================================================
    // CALCULER LE TOTAL DES RÈGLEMENTS CONFIRMÉS
    // ============================================================

    public async Task<decimal> GetTotalConfirmeByDeclarationAsync(
        Guid declarationFiscaleId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ReglementsFiscaux
            .Where(r =>
                r.DeclarationFiscaleId == declarationFiscaleId &&
                !r.EstSupprime &&
                !r.DeclarationFiscale.EstSupprime &&
                r.Statut == StatutReglementFiscal.Confirme)
            .SumAsync(
                r => r.Montant,
                cancellationToken);
    }

    // ============================================================
    // AJOUTER UN RÈGLEMENT FISCAL
    // ============================================================

    public async Task<ReglementFiscal> AddAsync(
        ReglementFiscal reglement,
        CancellationToken cancellationToken = default)
    {
        await _context.ReglementsFiscaux.AddAsync(
            reglement,
            cancellationToken);

        return reglement;
    }

    // ============================================================
    // MODIFIER UN RÈGLEMENT FISCAL
    // ============================================================

    public Task UpdateAsync(
        ReglementFiscal reglement,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reglement);

        var entry = _context.Entry(reglement);

        // Attacher uniquement le règlement si nécessaire.
        // Ne pas marquer automatiquement sa déclaration
        // comme modifiée à travers la navigation.
        if (entry.State == EntityState.Detached)
        {
            _context.ReglementsFiscaux.Attach(reglement);
        }

        _context.Entry(reglement).State = EntityState.Modified;

        return Task.CompletedTask;
    }

    // ============================================================
    // VÉRIFIER L'EXISTENCE D'UNE RÉFÉRENCE DE PAIEMENT
    // ============================================================

    public async Task<bool> ExistsAsync(
        Guid declarationFiscaleId,
        string referencePaiement,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(referencePaiement))
            return false;

        var reference = referencePaiement.Trim();

        return await _context.ReglementsFiscaux
            .AnyAsync(
                r =>
                    r.DeclarationFiscaleId == declarationFiscaleId &&
                    r.ReferencePaiement == reference &&
                    !r.EstSupprime &&
                    !r.DeclarationFiscale.EstSupprime,
                cancellationToken);
    }

    // ============================================================
    // ENREGISTRER LES MODIFICATIONS
    // ============================================================

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            if (EstViolationReferencePaiementUnique(ex))
            {
                throw new InvalidOperationException(
                    "Cette référence de paiement existe déjà pour cette déclaration.",
                    ex);
            }

            throw;
        }
    }

    // ============================================================
    // DÉTECTER LA VIOLATION DE L'INDEX UNIQUE
    // ============================================================

    private static bool EstViolationReferencePaiementUnique(
        DbUpdateException exception)
    {
        const string nomIndex =
            "IX_ReglementsFiscaux_Declaration_Reference";

        for (Exception? current = exception;
             current != null;
             current = current.InnerException)
        {
            if (current is Microsoft.Data.SqlClient.SqlException sqlException)
            {
                if ((sqlException.Number == 2601 ||
                     sqlException.Number == 2627) &&
                    sqlException.Message.Contains(
                        nomIndex,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // ============================================================
    // EXÉCUTER UNE OPÉRATION DANS UNE TRANSACTION
    // ============================================================

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var resultat = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return resultat;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch
            {
                // Ne pas masquer l'exception initiale.
            }

            throw;
        }
    }
}
