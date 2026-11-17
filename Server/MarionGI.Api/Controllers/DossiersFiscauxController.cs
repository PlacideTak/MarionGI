using MarionGI.Application.Dtos;
using MarionGI.Application.Interfaces;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DossiersFiscauxController : ControllerBase
{
    private readonly MarionDbContext _context;
    private readonly IDossierFiscalService _dossierFiscalService;

    public DossiersFiscauxController(
        MarionDbContext context,
        IDossierFiscalService dossierFiscalService)
    {
        _context = context;
        _dossierFiscalService = dossierFiscalService;
    }

    // ============================================================
    // GET : api/DossiersFiscaux
    // Liste des dossiers fiscaux de la société connectée
    // ============================================================

    [HttpGet]
    [Authorize(Policy = "DeclarationsFiscales.Read")]
    public async Task<IActionResult> GetDossiersFiscaux(
        CancellationToken cancellationToken)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
        {
            return Unauthorized(new
            {
                Message = "Impossible de déterminer le propriétaire connecté."
            });
        }

        var dossiers = await _dossierFiscalService.GetBySocieteAsync(
            societeId.Value,
            cancellationToken);

        return Ok(dossiers);
    }

    // ============================================================
    // GET : api/DossiersFiscaux/{id}
    // Détail d'un dossier avec ses déclarations
    // ============================================================

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "DeclarationsFiscales.Read")]
    public async Task<IActionResult> GetDossierFiscal(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "L'identifiant du dossier fiscal est invalide."
            });
        }

        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
        {
            return Unauthorized(new
            {
                Message = "Impossible de déterminer le propriétaire connecté."
            });
        }

        var dossier = await _dossierFiscalService.GetDetailAsync(
            id,
            cancellationToken);

        if (dossier == null || dossier.SocieteId != societeId.Value)
        {
            return NotFound(new
            {
                Message = $"Le dossier fiscal {id} n'a pas été trouvé."
            });
        }

        return Ok(dossier);
    }

    // ============================================================
    // GET : api/DossiersFiscaux/{id}/resume
    // Informations générales d'un dossier
    // ============================================================

    [HttpGet("{id:guid}/resume")]
    [Authorize(Policy = "DeclarationsFiscales.Read")]
    public async Task<IActionResult> GetResumeDossierFiscal(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "L'identifiant du dossier fiscal est invalide."
            });
        }

        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
        {
            return Unauthorized(new
            {
                Message = "Impossible de déterminer le propriétaire connecté."
            });
        }

        var dossier = await _dossierFiscalService.GetByIdAsync(
            id,
            cancellationToken);

        if (dossier == null || dossier.SocieteId != societeId.Value)
        {
            return NotFound(new
            {
                Message = $"Le dossier fiscal {id} n'a pas été trouvé."
            });
        }

        return Ok(dossier);
    }

    // ============================================================
    // PUT : api/DossiersFiscaux/{id}/statut
    // Modification du statut d'un dossier
    // ============================================================

    [HttpPut("{id:guid}/statut")]
    [Authorize(Policy = "DeclarationsFiscales.Update")]
    public async Task<IActionResult> ModifierStatutDossierFiscal(
        Guid id,
        [FromBody] ModifierStatutDossierFiscalRequest request,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "L'identifiant du dossier fiscal est invalide."
            });
        }

        if (request == null)
        {
            return BadRequest(new
            {
                Message = "Les données de modification sont obligatoires."
            });
        }

        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (societeId == null)
        {
            return Unauthorized(new
            {
                Message = "Impossible de déterminer le propriétaire connecté."
            });
        }

        // Vérifier que le dossier appartient à la société connectée.
        var dossierExistant = await _dossierFiscalService.GetByIdAsync(
            id,
            cancellationToken);

        if (dossierExistant == null ||
            dossierExistant.SocieteId != societeId.Value)
        {
            return NotFound(new
            {
                Message = $"Le dossier fiscal {id} n'a pas été trouvé."
            });
        }

        try
        {
            var resultat =
                await _dossierFiscalService.ModifierStatutAsync(
                    id,
                    request,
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
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                Message = ex.Message
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                Message = $"Le dossier fiscal {id} n'a pas été trouvé."
            });
        }
    }

    // ============================================================
    // IDENTITÉ DU PROPRIÉTAIRE CONNECTÉ
    // ============================================================

    private Guid? GetCurrentUserId()
    {
        var userIdClaim =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue("Id");

        return Guid.TryParse(userIdClaim, out var userId)
            ? userId
            : null;
    }

    private async Task<Guid?> GetSocieteIdUtilisateurConnecteAsync(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (userId == null)
        {
            return null;
        }

        return await _context.Utilisateurs
            .AsNoTracking()
            .Where(u =>
                u.Id == userId.Value &&
                !u.EstSupprime &&
                u.Statut)
            .Select(u => (Guid?)u.SocieteId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}