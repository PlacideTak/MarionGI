using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class DeclarationFiscaleVerificationService
    : IDeclarationFiscaleVerificationService
{
    private readonly IDeclarationFiscaleRepository _repository;

    public DeclarationFiscaleVerificationService(
        IDeclarationFiscaleRepository repository)
    {
        _repository = repository;
    }

    public async Task SoumettreAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        var declaration = await ObtenirDeclarationAsync(
            declarationId, societeId, cancellationToken);

        VerifierDossierOuvert(declaration);

        if (declaration.StatutVerification !=
                StatutVerificationDeclarationFiscale.NonSoumise &&
            declaration.StatutVerification !=
                StatutVerificationDeclarationFiscale.ACompleter)
        {
            throw new InvalidOperationException(
                "Seules les déclarations non soumises ou à compléter peuvent être soumises.");
        }

        declaration.StatutVerification =
            StatutVerificationDeclarationFiscale.AVerifier;

        declaration.DateSoumissionVerification = DateTime.UtcNow;
        declaration.DateValidation = null;
        declaration.MotifRejet = null;

        await EnregistrerEtActualiserDossierAsync(
            declaration, cancellationToken);
    }

    public async Task CommencerVerificationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        var declaration = await ObtenirDeclarationAsync(
            declarationId, societeId, cancellationToken);

        VerifierDossierOuvert(declaration);

        if (declaration.StatutVerification !=
            StatutVerificationDeclarationFiscale.AVerifier)
        {
            throw new InvalidOperationException(
                "Seule une déclaration en attente de vérification peut passer en vérification.");
        }

        declaration.StatutVerification =
            StatutVerificationDeclarationFiscale.EnVerification;

        await EnregistrerEtActualiserDossierAsync(
            declaration, cancellationToken);
    }

    public async Task DemanderComplementAsync(
        Guid declarationId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default)
    {
        ValiderMotif(motif);

        var declaration = await ObtenirDeclarationAsync(
            declarationId, societeId, cancellationToken);

        VerifierDossierOuvert(declaration);

        if (declaration.StatutVerification !=
            StatutVerificationDeclarationFiscale.EnVerification)
        {
            throw new InvalidOperationException(
                "La déclaration doit être en cours de vérification pour demander un complément.");
        }

        declaration.StatutVerification =
            StatutVerificationDeclarationFiscale.ACompleter;

        declaration.MotifRejet = motif.Trim();
        declaration.DateValidation = null;

        await EnregistrerEtActualiserDossierAsync(
            declaration, cancellationToken);
    }

    public async Task ValiderAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        var declaration = await ObtenirDeclarationAsync(
            declarationId, societeId, cancellationToken);

        VerifierDossierOuvert(declaration);

        if (declaration.StatutVerification !=
            StatutVerificationDeclarationFiscale.EnVerification)
        {
            throw new InvalidOperationException(
                "Seule une déclaration en cours de vérification peut être validée.");
        }

        declaration.StatutVerification =
            StatutVerificationDeclarationFiscale.Validee;

        declaration.DateValidation = DateTime.UtcNow;
        declaration.MotifRejet = null;

        await EnregistrerEtActualiserDossierAsync(
            declaration, cancellationToken);
    }

    public async Task RejeterAsync(
        Guid declarationId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default)
    {
        ValiderMotif(motif);

        var declaration = await ObtenirDeclarationAsync(
            declarationId, societeId, cancellationToken);

        VerifierDossierOuvert(declaration);

        if (declaration.StatutVerification !=
            StatutVerificationDeclarationFiscale.EnVerification)
        {
            throw new InvalidOperationException(
                "Seule une déclaration en cours de vérification peut être rejetée.");
        }

        declaration.StatutVerification =
            StatutVerificationDeclarationFiscale.Rejetee;

        declaration.MotifRejet = motif.Trim();
        declaration.DateValidation = null;

        await EnregistrerEtActualiserDossierAsync(
            declaration, cancellationToken);
    }

    private async Task<DeclarationFiscale> ObtenirDeclarationAsync(
        Guid declarationId,
        Guid societeId,
        CancellationToken cancellationToken)
    {
        var declaration =
            await _repository.GetByIdForVerificationAsync(
                declarationId,
                societeId,
                cancellationToken);

        if (declaration == null)
        {
            throw new KeyNotFoundException(
                "Déclaration fiscale introuvable.");
        }

        return declaration;
    }

    private static void VerifierDossierOuvert(
        DeclarationFiscale declaration)
    {
        if (declaration.DossierFiscal.Statut ==
            StatutDossierFiscal.Cloture)
        {
            throw new InvalidOperationException(
                "Impossible de modifier une déclaration appartenant à un dossier clôturé.");
        }
    }

    private static void ValiderMotif(string motif)
    {
        if (string.IsNullOrWhiteSpace(motif))
        {
            throw new ArgumentException(
                "Un motif obligatoire doit être fourni.");
        }

        if (motif.Trim().Length > 2000)
        {
            throw new ArgumentException(
                "Le motif ne peut pas dépasser 2000 caractères.");
        }
    }

    private async Task EnregistrerEtActualiserDossierAsync(
        DeclarationFiscale declaration,
        CancellationToken cancellationToken)
    {
        var declarations = await _repository.GetByDossierAsync(
            declaration.DossierFiscalId,
            cancellationToken);

        ActualiserStatutDossier(
            declaration.DossierFiscal,
            declarations);

        await _repository.SaveChangesAsync(cancellationToken);
    }

    private static void ActualiserStatutDossier(
        DossierFiscal dossier,
        List<DeclarationFiscale> declarations)
    {
        if (declarations.Count == 0)
        {
            dossier.Statut = StatutDossierFiscal.Ouvert;
            return;
        }

        if (declarations.Any(d =>
            d.StatutVerification ==
                StatutVerificationDeclarationFiscale.ACompleter ||
            d.StatutVerification ==
                StatutVerificationDeclarationFiscale.Rejetee))
        {
            dossier.Statut = StatutDossierFiscal.ACompleter;
            return;
        }

        if (declarations.Any(d =>
            d.StatutVerification ==
                StatutVerificationDeclarationFiscale.AVerifier ||
            d.StatutVerification ==
                StatutVerificationDeclarationFiscale.EnVerification))
        {
            dossier.Statut =
                StatutDossierFiscal.EnCoursDeVerification;
            return;
        }

        if (declarations.All(d =>
            d.StatutVerification ==
                StatutVerificationDeclarationFiscale.Validee))
        {
            dossier.Statut = StatutDossierFiscal.Valide;
            return;
        }

        dossier.Statut = StatutDossierFiscal.Ouvert;
    }
}
