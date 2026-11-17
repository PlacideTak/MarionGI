using MarionGI.Application.Dtos;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class DossierFiscalService : IDossierFiscalService
{
    private readonly IDossierFiscalRepository _repository;

    public DossierFiscalService(IDossierFiscalRepository repository)
    {
        _repository = repository;
    }

    public async Task<DossierFiscalDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var dossier = await _repository.GetByIdAsync(
            id,
            cancellationToken);

        return dossier == null ? null : MapToDto(dossier);
    }

    public async Task<DossierFiscalDetailDto?> GetDetailAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var dossier = await _repository.GetByIdWithDeclarationsAsync(
            id,
            cancellationToken);

        if (dossier == null)
            return null;

        var dto = new DossierFiscalDetailDto
        {
            Id = dossier.Id,
            SocieteId = dossier.SocieteId,
            SocieteNom = dossier.Societe?.Nom ?? string.Empty,
            AnneeFiscale = dossier.AnneeFiscale,
            DateOuverture = dossier.DateOuverture,
            DateCloture = dossier.DateCloture,
            Statut = dossier.Statut,
            NombreDeclarations = dossier.DeclarationsFiscales.Count,
            DateCreation = dossier.DateCreation
        };

        dto.Declarations = dossier.DeclarationsFiscales
            .Select(declaration => new DeclarationFiscaleResumeDto
            {
                Id = declaration.Id,
                TypeImpot = declaration.TypeImpot,
                BienImmobilierId = declaration.BienImmobilierId,
                BienImmobilierNom = declaration.BienImmobilier?.Nom,
                BaseImposable = declaration.BaseImposable,
                MontantImpot = declaration.MontantImpot,
                MontantImpotPrincipal = declaration.MontantImpotPrincipal,
                MontantCac = declaration.MontantCac,
                SoldeImpot = declaration.SoldeImpot,
                DateDeclaration = declaration.DateDeclaration,
                DateEcheance = declaration.DateEcheance,
                Statut = declaration.Statut
            })
            .ToList();

        return dto;
    }

    public async Task<List<DossierFiscalDto>> GetBySocieteAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.",
                nameof(societeId));

        var dossiers = await _repository.GetBySocieteAsync(
            societeId,
            cancellationToken);

        return dossiers
            .Select(MapToDto)
            .ToList();
    }

    public async Task<DossierFiscalDto> GetOrCreateAsync(
        Guid societeId,
        int anneeFiscale,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.",
                nameof(societeId));

        if (anneeFiscale <= 0)
            throw new ArgumentException(
                "L'année fiscale doit être valide.",
                nameof(anneeFiscale));

        // Rechercher d'abord le dossier annuel existant.
        var dossier = await _repository.GetBySocieteAndAnneeAsync(
            societeId,
            anneeFiscale,
            cancellationToken);

        if (dossier != null)
        {
            // Un dossier clôturé ne peut plus recevoir de nouvelles déclarations.
            if (dossier.Statut == StatutDossierFiscal.Cloture)
            {
                throw new InvalidOperationException(
                    $"Le dossier fiscal {anneeFiscale} est clôturé. " +
                    "Il ne peut plus recevoir de nouvelles déclarations.");
            }

            return MapToDto(dossier);
        }

        // Aucun dossier trouvé : création du dossier annuel.
        var nouveauDossier = new DossierFiscal
        {
            SocieteId = societeId,
            AnneeFiscale = anneeFiscale,
            DateOuverture = DateTime.UtcNow,
            Statut = StatutDossierFiscal.Ouvert
        };

        await _repository.AddAsync(
            nouveauDossier,
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        return MapToDto(nouveauDossier);
    }

    public async Task<DossierFiscalDto> ModifierStatutAsync(
        Guid dossierFiscalId,
        ModifierStatutDossierFiscalRequest request,
        CancellationToken cancellationToken = default)
    {
        if (dossierFiscalId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant du dossier fiscal est obligatoire.",
                nameof(dossierFiscalId));

        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(typeof(StatutDossierFiscal), request.Statut))
        {
            throw new ArgumentException(
                "Le statut du dossier fiscal est invalide.",
                nameof(request.Statut));
        }

        var dossier = await _repository.GetByIdAsync(
            dossierFiscalId,
            cancellationToken);

        if (dossier == null)
            throw new KeyNotFoundException(
                "Le dossier fiscal demandé est introuvable.");

        // Un dossier clôturé ne peut pas être rouvert.
        if (dossier.Statut == StatutDossierFiscal.Cloture &&
            request.Statut != StatutDossierFiscal.Cloture)
        {
            throw new InvalidOperationException(
                "Un dossier fiscal clôturé ne peut pas être rouvert.");
        }

        dossier.Statut = request.Statut;

        if (request.Statut == StatutDossierFiscal.Cloture)
        {
            dossier.DateCloture ??= DateTime.UtcNow;
        }
        else
        {
            dossier.DateCloture = null;
        }

        await _repository.UpdateAsync(
            dossier,
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        return MapToDto(dossier);
    }

    private static DossierFiscalDto MapToDto(DossierFiscal dossier)
    {
        return new DossierFiscalDto
        {
            Id = dossier.Id,
            SocieteId = dossier.SocieteId,
            SocieteNom = dossier.Societe?.Nom ?? string.Empty,
            AnneeFiscale = dossier.AnneeFiscale,
            DateOuverture = dossier.DateOuverture,
            DateCloture = dossier.DateCloture,
            Statut = dossier.Statut,
            NombreDeclarations = dossier.DeclarationsFiscales?.Count ?? 0,
            DateCreation = dossier.DateCreation
        };
    }
}
