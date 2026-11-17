using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IDeclarationFiscaleRepository
{
    Task<DeclarationFiscale?> GetByIdForVerificationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<List<DeclarationFiscale>> GetByDossierAsync(
        Guid dossierFiscalId,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
