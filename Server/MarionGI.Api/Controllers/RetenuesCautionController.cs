using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrateur,Admin,Gestionnaire")]
public class RetenuesCautionController : ControllerBase
{
    private readonly IRetenueCautionService _retenueService;

    public RetenuesCautionController(
        IRetenueCautionService retenueService)
    {
        _retenueService = retenueService;
    }

    [HttpGet("contrat/{contratId:guid}")]
    public async Task<IActionResult> ObtenirRetenues(
        Guid contratId,
        CancellationToken cancellationToken)
    {
        var societeId = ObtenirSocieteId();

        if (societeId == null)
            return Forbid();

        var retenues = await _retenueService.ObtenirRetenuesAsync(
            contratId,
            societeId.Value,
            cancellationToken);

        return Ok(retenues);
    }

    [HttpPost]
    public async Task<IActionResult> Enregistrer(
        [FromBody] RetenueCautionRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = ObtenirSocieteId();

        if (societeId == null)
            return Forbid();

        var retenue = await _retenueService.EnregistrerRetenueAsync(
            request,
            societeId.Value,
            cancellationToken);

        return Ok(retenue);
    }

    private Guid? ObtenirSocieteId()
    {
        var valeur = User.FindFirst("SocieteId")?.Value;

        return Guid.TryParse(valeur, out var societeId)
            ? societeId
            : null;
    }
}
