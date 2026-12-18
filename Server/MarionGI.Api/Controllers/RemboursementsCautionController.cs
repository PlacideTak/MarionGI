using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrateur,Admin,Gestionnaire")]
public class RemboursementsCautionController : ControllerBase
{
    private readonly IRemboursementCautionService _remboursementService;

    public RemboursementsCautionController(
        IRemboursementCautionService remboursementService)
    {
        _remboursementService = remboursementService;
    }

    [HttpGet("contrat/{contratId:guid}")]
    public async Task<IActionResult> ObtenirRemboursements(
        Guid contratId,
        CancellationToken cancellationToken)
    {
        try
        {
            var societeId = ObtenirSocieteId();

            if (societeId == null)
                return Forbid();

            var remboursements =
                await _remboursementService.ObtenirRemboursementsAsync(
                    contratId,
                    societeId.Value,
                    cancellationToken);

            return Ok(remboursements);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Enregistrer(
        [FromBody] RemboursementCautionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var societeId = ObtenirSocieteId();

            if (societeId == null)
                return Forbid();

            var remboursement =
            await _remboursementService.EnregistrerRemboursementAsync(
                request,
                societeId.Value,
                cancellationToken);

            return Ok(remboursement);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    private Guid? ObtenirSocieteId()
    {
        var valeur = User.FindFirst("SocieteId")?.Value;

        return Guid.TryParse(valeur, out var societeId)
            ? societeId
            : null;
    }
}
