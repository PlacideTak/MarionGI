using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class ReglementFiscalService : IReglementFiscalService
{
    private readonly IReglementFiscalRepository _reglementRepository;
    private readonly IDeclarationFiscaleRepository _declarationRepository;

    public ReglementFiscalService(
        IReglementFiscalRepository reglementRepository,
        IDeclarationFiscaleRepository declarationRepository)
    {
        _reglementRepository = reglementRepository;
        _declarationRepository = declarationRepository;
    }

    // ============================================================
    // RÉCUPÉRER UN RÈGLEMENT
    // ============================================================

    public async Task<ReglementFiscalDto?> GetByIdAsync(
        Guid id,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty || societeId == Guid.Empty)
            throw new ArgumentException(
                "Les identifiants du règlement et de la société sont obligatoires.");

        var reglement = await _reglementRepository
            .GetByIdWithDeclarationAsync(id, cancellationToken);

        if (reglement == null ||
            reglement.DeclarationFiscale.SocieteId != societeId)
        {
            return null;
        }

        return MapToDto(reglement);
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE DÉCLARATION
    // ============================================================

    public async Task<List<ReglementFiscalDto>> GetByDeclarationAsync(
        Guid declarationFiscaleId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (declarationFiscaleId == Guid.Empty ||
            societeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Les identifiants de la déclaration et de la société sont obligatoires.");
        }

        var declaration = await _declarationRepository
            .GetByIdForVerificationAsync(
                declarationFiscaleId,
                societeId,
                cancellationToken);

        if (declaration == null)
            throw new KeyNotFoundException(
                "La déclaration fiscale demandée est introuvable.");

        var reglements = await _reglementRepository
            .GetByDeclarationAsync(
                declarationFiscaleId,
                cancellationToken);

        return reglements
            .Select(MapToDto)
            .ToList();
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE SOCIÉTÉ
    // ============================================================

    public async Task<List<ReglementFiscalDto>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.",
                nameof(societeId));

        var reglements = await _reglementRepository
            .GetBySocieteAsync(societeId, cancellationToken);

        return reglements
            .Select(MapToDto)
            .ToList();
    }

    // ============================================================
    // ENREGISTRER UN RÈGLEMENT FISCAL
    // ============================================================


    public async Task<ReglementFiscalDto> EnregistrerAsync(
        Guid societeId,
        CreerReglementFiscalRequest request,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.",
                nameof(societeId));

        ArgumentNullException.ThrowIfNull(request);

        if (request.DeclarationFiscaleId == Guid.Empty)
            throw new ArgumentException(
                "La déclaration fiscale est obligatoire.");

        if (request.Montant <= 0)
            throw new ArgumentException(
                "Le montant du règlement doit être strictement positif.");

        if (request.DatePaiement == default)
            throw new ArgumentException(
                "La date du paiement est obligatoire.");

        if (!Enum.IsDefined(typeof(TypeReglementFiscal), request.TypeReglement))
            throw new ArgumentException(
                "Le type de règlement est invalide.");

        if (!Enum.IsDefined(typeof(ModePaiement), request.ModePaiement))
            throw new ArgumentException(
                "Le mode de paiement est invalide.");

        var referencePaiement = Normaliser(request.ReferencePaiement);

        return await _reglementRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                var declaration = await _declarationRepository
                    .GetByIdForVerificationAsync(
                        request.DeclarationFiscaleId,
                        societeId,
                        ct);

                if (declaration == null)
                    throw new KeyNotFoundException(
                        "La déclaration fiscale demandée est introuvable.");

                // Le dossier fiscal doit être ouvert.
                VerifierDossierOuvert(declaration);

                // Vérifier le statut de la déclaration.
                if (declaration.Statut != StatutDeclarationFiscale.Declaree &&
                    declaration.Statut != StatutDeclarationFiscale.ARegler &&
                    declaration.Statut != StatutDeclarationFiscale.PartiellementReglee &&
                    declaration.Statut != StatutDeclarationFiscale.EnRetard)
                {
                    throw new InvalidOperationException(
                        "Cette déclaration fiscale ne peut pas recevoir de règlement.");
                }

                if (declaration.MontantImpot <= 0)
                    throw new InvalidOperationException(
                        "Le montant de l'impôt de cette déclaration est invalide.");

                // Vérifier la référence du paiement.
                if (referencePaiement != null)
                {
                    var existe = await _reglementRepository.ExistsAsync(
                        declaration.Id,
                        referencePaiement,
                        ct);

                    if (existe)
                        throw new InvalidOperationException(
                            "Cette référence de paiement existe déjà pour cette déclaration.");
                }

                var reglement = new ReglementFiscal
                {
                    DeclarationFiscaleId = declaration.Id,
                    DeclarationFiscale = declaration,
                    TypeReglement = request.TypeReglement,
                    Montant = request.Montant,
                    DatePaiement = request.DatePaiement,
                    ModePaiement = request.ModePaiement,
                    Statut = StatutReglementFiscal.EnAttente,
                    ReferencePaiement = referencePaiement,
                    ReferenceQuittance = Normaliser(request.ReferenceQuittance),
                    CheminJustificatif = Normaliser(request.CheminJustificatif),
                    Observations = Normaliser(request.Observations),
                    EnregistreParUtilisateurId = request.EnregistreParUtilisateurId
                };

                await _reglementRepository.AddAsync(
                    reglement,
                    ct);

                await _reglementRepository.SaveChangesAsync(ct);

                return MapToDto(reglement);
            },
            cancellationToken);
    }



    // ============================================================
    // CONFIRMER UN RÈGLEMENT
    // ============================================================

    public async Task<ReglementFiscalDto> ConfirmerAsync(
        Guid reglementId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (reglementId == Guid.Empty || societeId == Guid.Empty)
            throw new ArgumentException(
                "Les identifiants du règlement et de la société sont obligatoires.");

        return await _reglementRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                var reglement = await _reglementRepository.GetByIdAsync(
                    reglementId,
                    ct);

                if (reglement == null)
                    throw new KeyNotFoundException(
                        "Le règlement fiscal demandé est introuvable.");

                var declaration = await _declarationRepository
                    .GetByIdForVerificationAsync(
                        reglement.DeclarationFiscaleId,
                        societeId,
                        ct);

                if (declaration == null)
                    throw new KeyNotFoundException(
                        "La déclaration fiscale associée est introuvable.");

                // Vérifier que le dossier fiscal est toujours ouvert.
                VerifierDossierOuvert(declaration);

                if (reglement.Statut != StatutReglementFiscal.EnAttente)
                    throw new InvalidOperationException(
                        "Seul un règlement en attente peut être confirmé.");

                if (reglement.Montant <= 0)
                    throw new InvalidOperationException(
                        "Le montant du règlement est invalide.");

                if (declaration.MontantImpot <= 0)
                    throw new InvalidOperationException(
                        "Le montant de l'impôt de cette déclaration est invalide.");

                // Recalculer le cumul à l'intérieur de la transaction.
                var totalDejaConfirme =
                    await _reglementRepository
                        .GetTotalConfirmeByDeclarationAsync(
                            declaration.Id,
                            ct);

                var nouveauTotal = totalDejaConfirme + reglement.Montant;

                if (nouveauTotal > declaration.MontantImpot)
                    throw new InvalidOperationException(
                        $"Ce règlement dépasse le solde fiscal disponible. " +
                        $"Montant dû : {declaration.MontantImpot:N2} FCFA. " +
                        $"Déjà payé : {totalDejaConfirme:N2} FCFA.");

                // Confirmer le règlement.
                reglement.Statut = StatutReglementFiscal.Confirme;
                reglement.DateConfirmation = DateTime.UtcNow;
                reglement.DeclarationFiscale = declaration;

                // Actualiser la déclaration.
                ActualiserStatutDeclaration(
                    declaration,
                    nouveauTotal);

                await _reglementRepository.UpdateAsync(
                    reglement,
                    ct);

                // Enregistrer les deux modifications dans la transaction.
                await _reglementRepository.SaveChangesAsync(ct);

                return MapToDto(reglement);
            },
            cancellationToken);
    }

    // ============================================================
    // REJETER UN RÈGLEMENT
    // ============================================================


    public async Task<ReglementFiscalDto> RejeterAsync(
        Guid reglementId,
        Guid societeId,
        string motif,
        CancellationToken cancellationToken = default)
    {
        if (reglementId == Guid.Empty || societeId == Guid.Empty)
            throw new ArgumentException(
                "Les identifiants du règlement et de la société sont obligatoires.");

        if (string.IsNullOrWhiteSpace(motif))
            throw new ArgumentException(
                "Le motif du rejet est obligatoire.",
                nameof(motif));

        return await _reglementRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                var reglement = await _reglementRepository.GetByIdAsync(
                    reglementId,
                    ct);

                if (reglement == null)
                    throw new KeyNotFoundException(
                        "Le règlement fiscal demandé est introuvable.");

                var declaration = await _declarationRepository
                    .GetByIdForVerificationAsync(
                        reglement.DeclarationFiscaleId,
                        societeId,
                        ct);

                if (declaration == null)
                    throw new KeyNotFoundException(
                        "La déclaration fiscale associée est introuvable.");

                if (reglement.Statut != StatutReglementFiscal.EnAttente)
                    throw new InvalidOperationException(
                        "Seul un règlement en attente peut être rejeté.");

                reglement.Statut = StatutReglementFiscal.Rejete;

                reglement.Observations = AjouterObservation(
                    reglement.Observations,
                    $"Rejet : {motif.Trim()}");

                reglement.DeclarationFiscale = declaration;

                await _reglementRepository.UpdateAsync(
                    reglement,
                    ct);

                await _reglementRepository.SaveChangesAsync(ct);

                return MapToDto(reglement);
            },
            cancellationToken);
    }

    // ============================================================
    // ANNULER UN RÈGLEMENT
    // ============================================================


    // ============================================================
    // ANNULER UN RÈGLEMENT FISCAL
    // ============================================================
    public async Task<ReglementFiscalDto> AnnulerAsync(
        Guid reglementId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (reglementId == Guid.Empty || societeId == Guid.Empty)
            throw new ArgumentException(
                "Les identifiants du règlement et de la société sont obligatoires.");

        return await _reglementRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                // 1. Récupérer le règlement avec suivi EF Core.
                var reglement = await _reglementRepository.GetByIdAsync(
                    reglementId,
                    ct);

                if (reglement == null)
                    throw new KeyNotFoundException(
                        "Le règlement fiscal demandé est introuvable.");

                // 2. Vérifier que la déclaration appartient à la société.
                var declaration = await _declarationRepository
                    .GetByIdForVerificationAsync(
                        reglement.DeclarationFiscaleId,
                        societeId,
                        ct);

                if (declaration == null)
                    throw new KeyNotFoundException(
                        "La déclaration fiscale associée est introuvable.");

                // 3. Seuls les règlements en attente ou confirmés
                // peuvent être annulés.
                if (reglement.Statut != StatutReglementFiscal.EnAttente &&
                    reglement.Statut != StatutReglementFiscal.Confirme)
                {
                    throw new InvalidOperationException(
                        "Seul un règlement en attente ou confirmé peut être annulé.");
                }

                // 4. Si le règlement est confirmé, recalculer
                // le cumul en excluant le règlement à annuler.
                if (reglement.Statut == StatutReglementFiscal.Confirme)
                {
                    var totalConfirme =
                        await _reglementRepository
                            .GetTotalConfirmeByDeclarationAsync(
                                declaration.Id,
                                ct);

                    var nouveauTotal = Math.Max(
                        0m,
                        totalConfirme - reglement.Montant);

                    ActualiserStatutDeclaration(
                        declaration,
                        nouveauTotal);
                }

                // 5. Annuler le règlement.
                reglement.Statut = StatutReglementFiscal.Annule;
                reglement.DeclarationFiscale = declaration;

                // 6. Enregistrer les modifications.
                await _reglementRepository.UpdateAsync(
                    reglement,
                    ct);

                await _reglementRepository.SaveChangesAsync(ct);

                return MapToDto(reglement);
            },
            cancellationToken);
    }

    // ============================================================
    // CALCULER LE SOLDE RESTANT D'UNE DÉCLARATION
    // ============================================================

    public async Task<decimal> GetSoldeRestantAsync(
        Guid declarationFiscaleId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (declarationFiscaleId == Guid.Empty ||
            societeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Les identifiants de la déclaration et de la société sont obligatoires.");
        }

        var declaration = await _declarationRepository
            .GetByIdForVerificationAsync(
                declarationFiscaleId,
                societeId,
                cancellationToken);

        if (declaration == null)
            throw new KeyNotFoundException(
                "La déclaration fiscale demandée est introuvable.");

        var totalConfirme =
            await _reglementRepository.GetTotalConfirmeByDeclarationAsync(
                declarationFiscaleId,
                cancellationToken);

        return Math.Max(
            0,
            declaration.MontantImpot - totalConfirme);
    }

    // ============================================================
    // RÉCUPÉRER UN RÈGLEMENT ET SA DÉCLARATION
    // ============================================================

    private async Task<(ReglementFiscal Reglement, DeclarationFiscale Declaration)>
        ObtenirReglementEtDeclarationAsync(
            Guid reglementId,
            Guid societeId,
            CancellationToken cancellationToken)
    {
        if (reglementId == Guid.Empty || societeId == Guid.Empty)
            throw new ArgumentException(
                "Les identifiants du règlement et de la société sont obligatoires.");

        var reglement = await _reglementRepository.GetByIdAsync(
            reglementId,
            cancellationToken);

        if (reglement == null)
            throw new KeyNotFoundException(
                "Le règlement fiscal demandé est introuvable.");

        var declaration = await _declarationRepository
            .GetByIdForVerificationAsync(
                reglement.DeclarationFiscaleId,
                societeId,
                cancellationToken);

        if (declaration == null)
            throw new KeyNotFoundException(
                "La déclaration fiscale associée est introuvable.");

        return (reglement, declaration);
    }

    // ============================================================
    // VÉRIFIER QUE LE DOSSIER FISCAL EST OUVERT
    // ============================================================

    private static void VerifierDossierOuvert(
        DeclarationFiscale declaration)
    {
        if (declaration.DossierFiscal == null)
            throw new InvalidOperationException(
                "Le dossier fiscal associé à cette déclaration est introuvable.");

        if (declaration.DossierFiscal.Statut == StatutDossierFiscal.Cloture)
            throw new InvalidOperationException(
                "Impossible d'effectuer cette opération : le dossier fiscal est clôturé.");
    }

    // ============================================================
    // ACTUALISER LE STATUT DE LA DÉCLARATION
    // ============================================================

    private static void ActualiserStatutDeclaration(
        DeclarationFiscale declaration,
        decimal totalConfirme)
    {
        if (totalConfirme >= declaration.MontantImpot)
        {
            declaration.Statut = StatutDeclarationFiscale.Reglee;
            return;
        }

        if (declaration.DateEcheance.HasValue &&
            declaration.DateEcheance.Value.Date < DateTime.UtcNow.Date)
        {
            declaration.Statut = StatutDeclarationFiscale.EnRetard;
            return;
        }

        if (totalConfirme > 0)
        {
            declaration.Statut =
                StatutDeclarationFiscale.PartiellementReglee;
            return;
        }

        declaration.Statut = StatutDeclarationFiscale.ARegler;
    }

    // ============================================================
    // MAPPING VERS DTO
    // ============================================================

    private static ReglementFiscalDto MapToDto(
        ReglementFiscal reglement)
    {
        return new ReglementFiscalDto
        {
            Id = reglement.Id,
            DeclarationFiscaleId = reglement.DeclarationFiscaleId,

            AnneeFiscale = reglement.DeclarationFiscale.AnneeFiscale,
            TypeImpot = reglement.DeclarationFiscale.TypeImpot,

            TypeReglement = reglement.TypeReglement,
            Montant = reglement.Montant,
            DatePaiement = reglement.DatePaiement,
            DateConfirmation = reglement.DateConfirmation,
            ModePaiement = reglement.ModePaiement,
            Statut = reglement.Statut,
            ReferencePaiement = reglement.ReferencePaiement,
            ReferenceQuittance = reglement.ReferenceQuittance,
            CheminJustificatif = reglement.CheminJustificatif,
            Observations = reglement.Observations,
            EnregistreParUtilisateurId =
                reglement.EnregistreParUtilisateurId,
            DateCreation = reglement.DateCreation
        };
    }

    // ============================================================
    // NORMALISER LES CHAÎNES
    // ============================================================

    private static string? Normaliser(string? valeur)
    {
        return string.IsNullOrWhiteSpace(valeur)
            ? null
            : valeur.Trim();
    }

    // ============================================================
    // AJOUTER UNE OBSERVATION
    // ============================================================

    private static string AjouterObservation(
        string? observationsExistantes,
        string nouvelleObservation)
    {
        return string.IsNullOrWhiteSpace(observationsExistantes)
            ? nouvelleObservation
            : $"{observationsExistantes.Trim()}{Environment.NewLine}{nouvelleObservation}";
    }
}
