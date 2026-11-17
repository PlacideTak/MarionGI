namespace MarionGI.Application.Interfaces;

public interface IDeclarationFiscaleVerificationService
{
    Task SoumettreAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task CommencerVerificationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task DemanderComplementAsync(
        Guid declarationId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default);

    Task ValiderAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task RejeterAsync(
        Guid declarationId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default);
}
