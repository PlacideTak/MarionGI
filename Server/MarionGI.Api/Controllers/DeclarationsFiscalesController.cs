using MarionGI.Application.Dtos;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DeclarationsFiscalesController : ControllerBase
{
    private readonly MarionDbContext _context;
    private readonly ICalculFiscalService _calculFiscalService;
    private readonly IDossierFiscalService _dossierFiscalService;
    private readonly IDeclarationFiscaleVerificationService _verificationService;

    public DeclarationsFiscalesController(
        MarionDbContext context,
        ICalculFiscalService calculFiscalService,
        IDossierFiscalService dossierFiscalService,
        IDeclarationFiscaleVerificationService verificationService)
    {
        _context = context;
        _calculFiscalService = calculFiscalService;
        _dossierFiscalService = dossierFiscalService;
        _verificationService = verificationService;
    }

    // ============================================================
    // CALCUL FISCAL
    // ============================================================


    [HttpPost("{id:guid}/calculer")]
    [Authorize(Policy = "DeclarationsFiscales.Update")]
    public async Task<IActionResult> CalculerDeclarationFiscale(
        Guid id,
        [FromBody] CalculerDeclarationFiscaleRequest request,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest(new
            {
                Message = "L'identifiant de la déclaration est invalide."
            });

        if (request == null)
            return BadRequest(new
            {
                Message = "La demande de calcul est obligatoire."
            });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(
            cancellationToken);

        var declaration = await _context.DeclarationsFiscales
            .AsNoTracking()
            .FirstOrDefaultAsync(d =>
                d.Id == id &&
                !d.EstSupprime &&
                d.SocieteId == societeId,
                cancellationToken);

        if (declaration == null)
            return NotFound(new
            {
                Message = "Déclaration fiscale introuvable."
            });

        if (!EstModifiable(declaration.StatutVerification))
        {
            return Conflict(new
            {
                Message = "Le calcul ne peut pas être effectué sur une déclaration soumise, en cours de vérification ou déjà validée."
            });
        }

        // Vérification de l'option de déduction des revenus fonciers.
        if (declaration.TypeImpot == TypeImpotFiscal.RevenusFonciers)
        {
            if (!declaration.OptionDeductionFiscaleId.HasValue)
            {
                return BadRequest(new
                {
                    Message = "Aucune option de déduction fiscale n'est associée à cette déclaration."
                });
            }

            var option = await _context.OptionsDeductionFiscales
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.Id == declaration.OptionDeductionFiscaleId.Value &&
                    o.SocieteId == societeId &&
                    o.AnneeFiscale == declaration.AnneeFiscale &&
                    !o.EstSupprime,
                    cancellationToken);

            if (option == null)
            {
                return BadRequest(new
                {
                    Message = "L'option de déduction fiscale est introuvable."
                });
            }

            // L'option n'est pas confirmée :
            // demander une confirmation explicite avant le calcul.
            if (!option.DateConfirmation.HasValue &&
                !request.ConfirmerPoursuite)
            {
                return Conflict(new
                {
                    Code = "OPTION_DEDUCTION_NON_CONFIRMEE",
                    ConfirmationRequise = true,
                    ModeDeduction = option.ModeDeduction,
                    AnneeFiscale = option.AnneeFiscale,
                    Message = $"L'option de déduction fiscale {option.AnneeFiscale} ({option.ModeDeduction}) n'est pas confirmée. Voulez-vous poursuivre le calcul avec cette option ?"
                });
            }
        }

        try
        {
            var resultat = await _calculFiscalService.CalculerDeclarationAsync(
                id,
                societeId,
                cancellationToken);

            return Ok(resultat);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                Message = ex.Message
            });
        }
    }


    private async Task<Guid> GetSocieteIdUtilisateurConnecteAsync(
      CancellationToken cancellationToken)
    {
        var utilisateurIdClaim =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(utilisateurIdClaim))
        {
            throw new UnauthorizedAccessException(
                "Impossible d'identifier l'utilisateur connecté.");
        }

        if (!Guid.TryParse(utilisateurIdClaim, out var utilisateurId))
        {
            throw new UnauthorizedAccessException(
                "L'identifiant de l'utilisateur connecté est invalide.");
        }

        var societeId = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => (Guid?)u.SocieteId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Aucune société n'est associée à cet utilisateur.");
        }

        return societeId.Value;
    }
    // ============================================================
    // SOUMETTRE À LA VÉRIFICATION
    // POST : api/DeclarationsFiscales/{id}/soumettre-verification
    // ============================================================

    [HttpPost("{id:guid}/soumettre-verification")]
    [Authorize(Policy = "DeclarationsFiscales.Verification")]
    public async Task<IActionResult> SoumettreVerification(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        return await ExecuterOperationVerificationAsync(
            () => _verificationService.SoumettreAsync(
                id, societeId, cancellationToken));
    }

    // ============================================================
    // COMMENCER LA VÉRIFICATION
    // POST : api/DeclarationsFiscales/{id}/commencer-verification
    // ============================================================

    [HttpPost("{id:guid}/commencer-verification")]
    [Authorize(Policy = "DeclarationsFiscales.Verification")]
    public async Task<IActionResult> CommencerVerification(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        return await ExecuterOperationVerificationAsync(
            () => _verificationService.CommencerVerificationAsync(
                id, societeId, cancellationToken));
    }

    // ============================================================
    // DEMANDER UN COMPLÉMENT
    // POST : api/DeclarationsFiscales/{id}/demander-complement
    // ============================================================

    [HttpPost("{id:guid}/demander-complement")]
    [Authorize(Policy = "DeclarationsFiscales.Verification")]
    public async Task<IActionResult> DemanderComplement(
        Guid id,
        [FromBody] MotifVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Motif))
            return BadRequest(new { Message = "Le motif de la demande de complément est obligatoire." });

        if (request.Motif.Trim().Length > 2000)
            return BadRequest(new { Message = "Le motif ne doit pas dépasser 2 000 caractères." });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        return await ExecuterOperationVerificationAsync(
            () => _verificationService.DemanderComplementAsync(
                id,
                societeId,
                request.Motif.Trim(),
                cancellationToken));
    }

    // ============================================================
    // VALIDER
    // POST : api/DeclarationsFiscales/{id}/valider
    // ============================================================

    [HttpPost("{id:guid}/valider")]
    [Authorize(Policy = "DeclarationsFiscales.Verification")]
    public async Task<IActionResult> ValiderDeclaration(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        return await ExecuterOperationVerificationAsync(
            () => _verificationService.ValiderAsync(
                id, societeId, cancellationToken));
    }

    // ============================================================
    // REJETER
    // POST : api/DeclarationsFiscales/{id}/rejeter
    // ============================================================

    [HttpPost("{id:guid}/rejeter")]
    [Authorize(Policy = "DeclarationsFiscales.Verification")]
    public async Task<IActionResult> RejeterDeclaration(
        Guid id,
        [FromBody] MotifVerificationRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Motif))
            return BadRequest(new { Message = "Le motif du rejet est obligatoire." });

        if (request.Motif.Trim().Length > 2000)
            return BadRequest(new { Message = "Le motif ne doit pas dépasser 2 000 caractères." });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        return await ExecuterOperationVerificationAsync(
            () => _verificationService.RejeterAsync(
                id,
                societeId,
                request.Motif.Trim(),
                cancellationToken));
    }

    // ============================================================
    // GET : LISTE DES DÉCLARATIONS
    // ============================================================

    [HttpGet]
    [Authorize(Policy = "DeclarationsFiscales.Read")]
    public async Task<IActionResult> GetDeclarationsFiscales(
        CancellationToken cancellationToken)
    {
        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        var declarations = await _context.DeclarationsFiscales
            .AsNoTracking()
            .Where(d => !d.EstSupprime && d.SocieteId == societeId)
            .OrderByDescending(d => d.AnneeFiscale)
            .ThenByDescending(d => d.DateCreation)
            .Select(d => new
            {
                d.Id,
                d.SocieteId,
                d.BienImmobilierId,

                BienImmobilier = d.BienImmobilier == null
                    ? null
                    : new
                    {
                        d.BienImmobilier.Id,
                        d.BienImmobilier.Reference,
                        d.BienImmobilier.Nom,
                        d.BienImmobilier.Adresse,
                        d.BienImmobilier.Ville
                    },

                d.AnneeFiscale,
                d.TypeImpot,
                d.BaseImposable,
                d.MontantImpot,
                d.MontantImpotPrincipal,
                d.TauxCac,
                d.MontantCac,
                d.DateEcheance,
                d.DateDeclaration,
                d.ReferenceDeclaration,
                d.Observations,
                d.Statut,

                // Vérification fiscale
                d.StatutVerification,
                d.DateSoumissionVerification,
                d.DateValidation,
                d.MotifRejet,

                d.OptionDeductionFiscaleId,
                d.ModeDeduction,
                d.TotalLoyersBruts,
                d.ChargesForfaitaires,
                d.ChargesReellesDeclarees,
                d.ChargesReellesAdmissibles,
                d.RevenuNetFoncier,
                d.AcomptesVerses,
                d.SoldeImpot,
                d.DateCalcul,

                NombreChargesRetenues = d.ChargesRetenues
                    .Count(c => !c.EstSupprime),

                d.DateCreation
            })
            .ToListAsync(cancellationToken);

        return Ok(declarations);
    }

    // ============================================================
    // GET : DÉTAIL D'UNE DÉCLARATION
    // ============================================================

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "DeclarationsFiscales.Read")]
    public async Task<IActionResult> GetDeclarationFiscale(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest(new { Message = "L'identifiant de la déclaration est invalide." });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        var declaration = await _context.DeclarationsFiscales
            .AsNoTracking()
            .Where(d =>
                d.Id == id &&
                !d.EstSupprime &&
                d.SocieteId == societeId)
            .Select(d => new
            {
                d.Id,
                d.SocieteId,
                d.BienImmobilierId,

                BienImmobilier = d.BienImmobilier == null
                    ? null
                    : new
                    {
                        d.BienImmobilier.Id,
                        d.BienImmobilier.Reference,
                        d.BienImmobilier.Nom,
                        d.BienImmobilier.Adresse,
                        d.BienImmobilier.Ville,
                        d.BienImmobilier.Quartier
                    },

                d.AnneeFiscale,
                d.TypeImpot,
                d.BaseImposable,
                d.MontantImpot,
                d.DateEcheance,
                d.DateDeclaration,
                d.ReferenceDeclaration,
                d.Observations,
                d.Statut,
                d.MontantImpotPrincipal,
                d.TauxCac,
                d.MontantCac,

                // Vérification fiscale
                d.StatutVerification,
                d.DateSoumissionVerification,
                d.DateValidation,
                d.MotifRejet,

                d.OptionDeductionFiscaleId,
                d.ModeDeduction,
                d.TotalLoyersBruts,
                d.ChargesForfaitaires,
                d.ChargesReellesDeclarees,
                d.ChargesReellesAdmissibles,
                d.RevenuNetFoncier,
                d.AcomptesVerses,
                d.SoldeImpot,
                d.DateCalcul,

                ChargesRetenues = d.ChargesRetenues
                    .Where(c => !c.EstSupprime)
                    .OrderBy(c => c.DateDepense)
                    .Select(c => new
                    {
                        c.Id,
                        c.ChargeBienId,
                        c.DescriptionCharge,
                        c.DateDepense,
                        c.MontantTTC,
                        c.StatutDeductibilite,
                        c.MontantRetenu
                    })
                    .ToList(),

                d.DateCreation
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (declaration == null)
            return NotFound(new { Message = $"La déclaration fiscale {id} n'a pas été trouvée." });

        return Ok(declaration);
    }

    // ============================================================
    // POST : CRÉATION D'UNE DÉCLARATION
    // ============================================================

    [HttpPost]
    [Authorize(Policy = "DeclarationsFiscales.Create")]
    public async Task<IActionResult> CreateDeclarationFiscale(
        [FromBody] DeclarationFiscaleRequest dto,
        CancellationToken cancellationToken)
    {
        if (dto == null)
            return BadRequest(new { Message = "Les données de la déclaration sont obligatoires." });

        var erreur = ValiderDeclaration(dto);

        if (erreur != null)
            return BadRequest(new { Message = erreur });

        erreur = ValiderPerimetreDeclaration(dto);

        if (erreur != null)
            return BadRequest(new { Message = erreur });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        var declarationExiste = await DeclarationExisteDejaAsync(
            societeId,
            dto.AnneeFiscale,
            dto.TypeImpot,
            dto.BienImmobilierId,
            null,
            cancellationToken);

        if (declarationExiste)
            return Conflict(new { Message = ObtenirMessageDoublon(dto.TypeImpot) });

        if (dto.BienImmobilierId.HasValue)
        {
            var bienExiste = await _context.BiensImmobiliers
                .AsNoTracking()
                .AnyAsync(b =>
                    b.Id == dto.BienImmobilierId.Value &&
                    !b.EstSupprime &&
                    b.SocieteId == societeId,
                    cancellationToken);

            if (!bienExiste)
                return BadRequest(new { Message = "Le bien immobilier est introuvable ou n'appartient pas au propriétaire connecté." });
        }

        OptionDeductionFiscale? option = null;

        if (dto.OptionDeductionFiscaleId.HasValue)
        {
            option = await _context.OptionsDeductionFiscales
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.Id == dto.OptionDeductionFiscaleId.Value &&
                    !o.EstSupprime &&
                    o.SocieteId == societeId &&
                    o.AnneeFiscale == dto.AnneeFiscale,
                    cancellationToken);

            if (option == null)
                return BadRequest(new { Message = "L'option de déduction fiscale est introuvable, ne correspond pas à l'année fiscale ou n'appartient pas au propriétaire connecté." });
        }

        DossierFiscalDto dossierFiscal;

        try
        {
            dossierFiscal = await _dossierFiscalService.GetOrCreateAsync(
                societeId,
                dto.AnneeFiscale,
                cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }

        var declaration = new DeclarationFiscale
        {
            Id = Guid.NewGuid(),
            SocieteId = societeId,
            DossierFiscalId = dossierFiscal.Id,
            BienImmobilierId = dto.BienImmobilierId,
            AnneeFiscale = dto.AnneeFiscale,
            TypeImpot = dto.TypeImpot,
            BaseImposable = dto.BaseImposable,
            MontantImpot = dto.MontantImpot,
            DateEcheance = dto.DateEcheance,
            DateDeclaration = dto.DateDeclaration,
            ReferenceDeclaration = NormaliserTexteOptionnel(dto.ReferenceDeclaration),
            Observations = NormaliserTexteOptionnel(dto.Observations),
            Statut = dto.Statut,
            OptionDeductionFiscaleId = option?.Id,
            ModeDeduction = option?.ModeDeduction,

            StatutVerification = StatutVerificationDeclarationFiscale.NonSoumise,
            DateSoumissionVerification = null,
            DateValidation = null,
            MotifRejet = null,

            TotalLoyersBruts = null,
            ChargesForfaitaires = null,
            ChargesReellesDeclarees = null,
            ChargesReellesAdmissibles = null,
            RevenuNetFoncier = null,
            AcomptesVerses = null,
            SoldeImpot = null,
            DateCalcul = null,
            MontantImpotPrincipal = null,
            TauxCac = null,
            MontantCac = null,
            DateCreation = DateTime.UtcNow,
            EstSupprime = false
        };

        _context.DeclarationsFiscales.Add(declaration);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EstViolationUnicite(ex))
        {
            return Conflict(new { Message = ObtenirMessageDoublon(dto.TypeImpot) });
        }

        return CreatedAtAction(
            nameof(GetDeclarationFiscale),
            new { id = declaration.Id },
            new
            {
                declaration.Id,
                declaration.SocieteId,
                declaration.BienImmobilierId,
                declaration.AnneeFiscale,
                declaration.TypeImpot,
                declaration.BaseImposable,
                declaration.MontantImpot,
                declaration.MontantImpotPrincipal,
                declaration.TauxCac,
                declaration.MontantCac,
                declaration.DateEcheance,
                declaration.DateDeclaration,
                declaration.ReferenceDeclaration,
                declaration.Observations,
                declaration.Statut,
                declaration.StatutVerification,
                declaration.DateSoumissionVerification,
                declaration.DateValidation,
                declaration.MotifRejet,
                declaration.OptionDeductionFiscaleId,
                declaration.ModeDeduction,
                declaration.DateCreation
            });
    }

    // ============================================================
    // PUT : MODIFICATION D'UNE DÉCLARATION
    // ============================================================


    [HttpPut("{id:guid}")]
    [Authorize(Policy = "DeclarationsFiscales.Update")]
    public async Task<IActionResult> UpdateDeclarationFiscale(
        Guid id,
        [FromBody] DeclarationFiscaleRequest dto,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest(new
            {
                Message = "L'identifiant de la déclaration est invalide."
            });

        if (dto == null)
            return BadRequest(new
            {
                Message = "Les données de la déclaration sont obligatoires."
            });

        if (dto.Id != id)
            return BadRequest(new
            {
                Message = "L'ID fourni ne correspond pas à la déclaration."
            });

        var erreur = ValiderDeclaration(dto);

        if (erreur != null)
            return BadRequest(new { Message = erreur });

        erreur = ValiderPerimetreDeclaration(dto);

        if (erreur != null)
            return BadRequest(new { Message = erreur });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(
            cancellationToken);

        var declaration = await _context.DeclarationsFiscales
            .FirstOrDefaultAsync(d =>
                d.Id == id &&
                !d.EstSupprime &&
                d.SocieteId == societeId,
                cancellationToken);

        if (declaration == null)
            return NotFound(new
            {
                Message = $"La déclaration fiscale {id} n'a pas été trouvée."
            });

        if (!EstModifiable(declaration.StatutVerification))
        {
            return Conflict(new
            {
                Message = "Cette déclaration ne peut plus être modifiée dans son état actuel de vérification."
            });
        }

        // Vérifier si la déclaration a déjà fait l'objet d'un calcul.
        // Cela couvre les revenus fonciers et la propriété foncière.
        var declarationDejaCalculee =
            declaration.DateCalcul.HasValue ||
            await _context.DeclarationsChargesBiens.AnyAsync(c =>
                c.DeclarationFiscaleId == declaration.Id &&
                !c.EstSupprime,
                cancellationToken) ||
            await _context.DeclarationsBiensFiscaux.AnyAsync(b =>
                b.DeclarationFiscaleId == declaration.Id &&
                !b.EstSupprime,
                cancellationToken);

        // Empêcher la modification des paramètres structurants
        // d'une déclaration ayant déjà été calculée.
        if (declarationDejaCalculee &&
            (declaration.AnneeFiscale != dto.AnneeFiscale ||
             declaration.OptionDeductionFiscaleId != dto.OptionDeductionFiscaleId ||
             declaration.BienImmobilierId != dto.BienImmobilierId ||
             declaration.TypeImpot != dto.TypeImpot))
        {
            return BadRequest(new
            {
                Message = "Cette déclaration possède déjà un calcul fiscal ou des éléments fiscaux retenus. Son année, son bien, son type d'impôt et son option de déduction ne peuvent plus être modifiés directement. Un processus de recalcul est nécessaire."
            });
        }

        // Vérifier les éventuels doublons.
        var declarationExiste = await DeclarationExisteDejaAsync(
            societeId,
            dto.AnneeFiscale,
            dto.TypeImpot,
            dto.BienImmobilierId,
            declaration.Id,
            cancellationToken);

        if (declarationExiste)
        {
            return Conflict(new
            {
                Message = ObtenirMessageDoublon(dto.TypeImpot)
            });
        }

        // Vérifier que le bien appartient à la société.
        if (dto.BienImmobilierId.HasValue)
        {
            var bienExiste = await _context.BiensImmobiliers
                .AsNoTracking()
                .AnyAsync(b =>
                    b.Id == dto.BienImmobilierId.Value &&
                    !b.EstSupprime &&
                    b.SocieteId == societeId,
                    cancellationToken);

            if (!bienExiste)
            {
                return BadRequest(new
                {
                    Message = "Le bien immobilier est introuvable ou n'appartient pas au propriétaire connecté."
                });
            }
        }

        // Vérifier l'option de déduction, si elle est renseignée.
        OptionDeductionFiscale? option = null;

        if (dto.OptionDeductionFiscaleId.HasValue)
        {
            option = await _context.OptionsDeductionFiscales
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.Id == dto.OptionDeductionFiscaleId.Value &&
                    !o.EstSupprime &&
                    o.SocieteId == societeId &&
                    o.AnneeFiscale == dto.AnneeFiscale,
                    cancellationToken);

            if (option == null)
            {
                return BadRequest(new
                {
                    Message = "L'option de déduction fiscale est introuvable, ne correspond pas à l'année fiscale ou n'appartient pas au propriétaire connecté."
                });
            }
        }

        // Mettre à jour la déclaration.
        declaration.BienImmobilierId = dto.BienImmobilierId;
        declaration.AnneeFiscale = dto.AnneeFiscale;
        declaration.TypeImpot = dto.TypeImpot;
        declaration.BaseImposable = dto.BaseImposable;
        declaration.MontantImpot = dto.MontantImpot;
        declaration.DateEcheance = dto.DateEcheance;
        declaration.DateDeclaration = dto.DateDeclaration;

        declaration.ReferenceDeclaration =
            NormaliserTexteOptionnel(dto.ReferenceDeclaration);

        declaration.Observations =
            NormaliserTexteOptionnel(dto.Observations);

        declaration.Statut = dto.Statut;

        declaration.OptionDeductionFiscaleId = option?.Id;
        declaration.ModeDeduction = option?.ModeDeduction;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EstViolationUnicite(ex))
        {
            return Conflict(new
            {
                Message = ObtenirMessageDoublon(dto.TypeImpot)
            });
        }

        return NoContent();
    }


    // ============================================================
    // DELETE : SUPPRESSION LOGIQUE
    // ============================================================

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "DeclarationsFiscales.Delete")]
    public async Task<IActionResult> DeleteDeclarationFiscale(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
            return BadRequest(new { Message = "L'identifiant de la déclaration est invalide." });

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
            return Unauthorized(new { Message = "Impossible de déterminer le propriétaire connecté." });

        var declaration = await _context.DeclarationsFiscales
            .FirstOrDefaultAsync(d =>
                d.Id == id &&
                !d.EstSupprime &&
                d.SocieteId == societeId,
                cancellationToken);

        if (declaration == null)
            return NotFound(new { Message = $"La déclaration fiscale {id} n'a pas été trouvée." });

        if (!EstModifiable(declaration.StatutVerification))
        {
            return Conflict(new
            {
                Message = "Une déclaration soumise, en cours de vérification ou validée ne peut pas être supprimée."
            });
        }

        declaration.EstSupprime = true;
        declaration.DateSuppression = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    // ============================================================
    // EXÉCUTION COMMUNE DES OPÉRATIONS DE VÉRIFICATION
    // ============================================================

    private async Task<IActionResult> ExecuterOperationVerificationAsync(
        Func<Task> operation)
    {
        try
        {
            await operation();
            return Ok(new { Message = "L'opération de vérification a été effectuée avec succès." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
    }

    // ============================================================
    // ÉTATS AUTORISANT LA MODIFICATION
    // ============================================================

    private static bool EstModifiable(
        StatutVerificationDeclarationFiscale statut)
    {
        return statut == StatutVerificationDeclarationFiscale.NonSoumise ||
               statut == StatutVerificationDeclarationFiscale.ACompleter;
    }

    // ============================================================
    // VALIDATION DU PÉRIMÈTRE FISCAL
    // ============================================================

    private static string? ValiderPerimetreDeclaration(
     DeclarationFiscaleRequest dto)
    {
        switch (dto.TypeImpot)
        {
            case TypeImpotFiscal.RevenusFonciers:
                if (dto.BienImmobilierId.HasValue)
                    return "Une déclaration de revenus fonciers doit être globale à la société. Aucun bien immobilier ne doit être sélectionné.";

                if (!dto.OptionDeductionFiscaleId.HasValue)
                    return "Une option de déduction fiscale doit être sélectionnée pour une déclaration de revenus fonciers.";
                break;

            case TypeImpotFiscal.ProprieteFonciere:
                if (dto.BienImmobilierId.HasValue)
                    return "Une déclaration de propriété foncière doit être globale à la société. Aucun bien immobilier ne doit être sélectionné.";

                if (dto.OptionDeductionFiscaleId.HasValue)
                    return "L'option de déduction des revenus fonciers ne s'applique pas à une déclaration de propriété foncière.";
                break;

            default:
                if (dto.BienImmobilierId.HasValue)
                    return "Ce type de déclaration doit être global à la société. Aucun bien immobilier ne doit être sélectionné.";

                if (dto.OptionDeductionFiscaleId.HasValue)
                    return "L'option de déduction fiscale est réservée aux déclarations de revenus fonciers.";
                break;
        }

        return null;
    }

    // ============================================================
    // VALIDATION DES DONNÉES
    // ============================================================

    private static string? ValiderDeclaration(
        DeclarationFiscaleRequest dto)
    {
        if (dto.AnneeFiscale < 1900 || dto.AnneeFiscale > 2100)
            return "L'année fiscale doit être comprise entre 1900 et 2100.";

        if (!Enum.IsDefined(typeof(TypeImpotFiscal), dto.TypeImpot))
            return "Le type d'impôt sélectionné est invalide.";

        if (dto.TypeImpot == TypeImpotFiscal.NonDefini)
            return "Vous devez sélectionner un type d'impôt valide.";

        if (!Enum.IsDefined(typeof(StatutDeclarationFiscale), dto.Statut))
            return "Le statut de la déclaration est invalide.";

        if (dto.BaseImposable.HasValue && dto.BaseImposable.Value < 0)
            return "La base imposable ne peut pas être négative.";

        if (dto.MontantImpot < 0)
            return "Le montant de l'impôt ne peut pas être négatif.";

        if (dto.ReferenceDeclaration?.Trim().Length > 200)
            return "La référence de la déclaration ne doit pas dépasser 200 caractères.";

        if (dto.Observations?.Trim().Length > 2000)
            return "Les observations ne doivent pas dépasser 2 000 caractères.";

        if (dto.DateDeclaration.HasValue && dto.DateDeclaration.Value == default)
            return "La date de déclaration est invalide.";

        if (dto.DateEcheance.HasValue && dto.DateEcheance.Value == default)
            return "La date d'échéance est invalide.";

        return null;
    }

    // ============================================================
    // VÉRIFICATION DES DOUBLONS
    // ============================================================

    private async Task<bool> DeclarationExisteDejaAsync(
        Guid societeId,
        int anneeFiscale,
        TypeImpotFiscal typeImpot,
        Guid? bienImmobilierId,
        Guid? declarationIdExclue,
        CancellationToken cancellationToken)
    {
        var query = _context.DeclarationsFiscales
            .AsNoTracking()
            .Where(d =>
                !d.EstSupprime &&
                d.SocieteId == societeId &&
                d.AnneeFiscale == anneeFiscale &&
                d.TypeImpot == typeImpot);

        if (declarationIdExclue.HasValue)
            query = query.Where(d => d.Id != declarationIdExclue.Value);

        if (typeImpot == TypeImpotFiscal.RevenusFonciers)
            query = query.Where(d => d.BienImmobilierId == null);
        else if (typeImpot == TypeImpotFiscal.ProprieteFonciere)
            query = query.Where(d => d.BienImmobilierId == bienImmobilierId);
        else
            query = query.Where(d => d.BienImmobilierId == null);

        return await query.AnyAsync(cancellationToken);
    }

    private static string ObtenirMessageDoublon(TypeImpotFiscal typeImpot)
    {
        return typeImpot switch
        {
            TypeImpotFiscal.RevenusFonciers =>
                "Une déclaration globale de revenus fonciers existe déjà pour cette société et cette année fiscale.",

            TypeImpotFiscal.ProprieteFonciere =>
                "Une déclaration de propriété foncière existe déjà pour ce bien et cette année fiscale.",

            _ =>
                "Une déclaration de ce type existe déjà pour cette société et cette année fiscale."
        };
    }

    // ============================================================
    // VIOLATIONS D'UNICITÉ SQL SERVER
    // ============================================================

    private static bool EstViolationUnicite(DbUpdateException exception)
    {
        return exception.GetBaseException() is SqlException sqlException &&
               (sqlException.Number == 2601 || sqlException.Number == 2627);
    }

    // ============================================================
    // NORMALISATION DES TEXTES
    // ============================================================

    private static string? NormaliserTexteOptionnel(string? valeur)
    {
        return string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
    }
}

    // ============================================================
    // IDENTITÉ DU PROPRIÉTA