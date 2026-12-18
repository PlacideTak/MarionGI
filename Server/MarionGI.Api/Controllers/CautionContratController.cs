using MarionGI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrateur,Admin,Gestionnaire")]
public class CautionContratController : ControllerBase
{
    private readonly ICautionContratService _cautionService;

    public CautionContratController(
        ICautionContratService cautionService)
    {
        _cautionService = cautionService;
    }

    [HttpGet("contrat/{contratId:guid}")]
    public async Task<IActionResult> ObtenirSituation(
        Guid contratId,
        CancellationToken cancellationToken)
    {
        try
        {
            var societeId = ObtenirSocieteId();

            if (societeId == null)
                return Forbid();

            var situation = await _cautionService.ObtenirSituationCautionAsync(
                contratId,
                societeId.Value,
                cancellationToken);

            return Ok(situation);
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
