using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReglementsFiscauxController : ControllerBase
{
    private readonly IReglementFiscalService _reglementFiscalService;

    public ReglementsFiscauxController(
        IReglementFiscalService reglementFiscalService)
    {
        _reglementFiscalService = reglementFiscalService;
    }

    // ============================================================
    // RÉCUPÉRER LA SOCIÉTÉ DE L'UTILISATEUR CONNECTÉ
    // ============================================================

    private Guid? GetSocieteId()
    {
        var claim = User.FindFirst("SocieteId")?.Value;

        return Guid.TryParse(claim, out var id) ? id : null;
    }

    // ============================================================
    // RÉCUPÉRER UN RÈGLEMENT
    // ============================================================

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "ReglementsFiscaux.Read")]
    public async Task<IActionResult> GetById(
    Guid id,
    CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.GetByIdAsync(
                id,
                societeId.Value,
                cancellationToken);

            if (resultat == null)
                return NotFound("Règlement fiscal introuvable.");

            return Ok(resultat);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // RÉCUPÉRER LES RÈGLEMENTS D'UNE DÉCLARATION
    // ============================================================

    [HttpGet("declaration/{declarationId:guid}")]
    public async Task<IActionResult> GetByDeclaration(
        Guid declarationId,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.GetByDeclarationAsync(
                declarationId,
                societeId.Value,
                cancellationToken);

            return Ok(resultat);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // RÉCUPÉRER TOUS LES RÈGLEMENTS DE LA SOCIÉTÉ
    // ============================================================

    [HttpGet("societe")]
    public async Task<IActionResult> GetBySociete(
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.GetBySocieteAsync(
                societeId.Value,
                cancellationToken);

            return Ok(resultat);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // ENREGISTRER UN RÈGLEMENT
    // ============================================================

    [HttpPost]
    [Authorize(Policy = "ReglementsFiscaux.Create")]
    public async Task<IActionResult> Enregistrer(
        [FromBody] CreerReglementFiscalRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.EnregistrerAsync(
                societeId.Value,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = resultat.Id },
                resultat);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // CONFIRMER UN RÈGLEMENT
    // ============================================================

    [HttpPut("{id:guid}/confirmer")]
    public async Task<IActionResult> Confirmer(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.ConfirmerAsync(
                id,
                societeId.Value,
                cancellationToken);

            return Ok(resultat);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // REJETER UN RÈGLEMENT
    // ============================================================

    [HttpPut("{id:guid}/rejeter")]
    public async Task<IActionResult> Rejeter(
        Guid id,
        [FromBody] RejeterReglementFiscalRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        if (string.IsNullOrWhiteSpace(request.Motif))
            return BadRequest("Le motif du rejet est obligatoire.");

        try
        {
            var resultat = await _reglementFiscalService.RejeterAsync(
                id,
                societeId.Value,
                request.Motif,
                cancellationToken);

            return Ok(resultat);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // ANNULER UN RÈGLEMENT
    // ============================================================

    [HttpPut("{id:guid}/annuler")]
    public async Task<IActionResult> Annuler(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var resultat = await _reglementFiscalService.AnnulerAsync(
                id,
                societeId.Value,
                cancellationToken);

            return Ok(resultat);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }

    // ============================================================
    // CONSULTER LE SOLDE RESTANT D'UNE DÉCLARATION
    // ============================================================

    [HttpGet("declaration/{declarationId:guid}/solde")]
    public async Task<IActionResult> GetSoldeRestant(
        Guid declarationId,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized("Société non identifiée.");

        try
        {
            var solde = await _reglementFiscalService.GetSoldeRestantAsync(
                declarationId,
                societeId.Value,
                cancellationToken);

            return Ok(new
            {
                DeclarationFiscaleId = declarationId,
                SoldeRestant = solde
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = ex.Message });
        }
    }
}
