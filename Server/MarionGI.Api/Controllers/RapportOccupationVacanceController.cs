using MarionGI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrateur,Gestionnaire")]
public class RapportOccupationVacanceController : ControllerBase
{
    private readonly IRapportOccupationVacanceService _service;

    public RapportOccupationVacanceController(
        IRapportOccupationVacanceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GenererRapport(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        [FromQuery] Guid? bienImmobilierId = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetIdentite(out var societeId))
            return Unauthorized();

        if (dateDebut == default || dateFin == default)
        {
            return BadRequest(
                "Les dates de début et de fin sont obligatoires.");
        }

        if (dateDebut.Date > dateFin.Date)
        {
            return BadRequest(
                "La date de début doit être antérieure ou égale à la date de fin.");
        }

        try
        {
            var rapport = await _service.GenererRapportAsync(
                societeId,
                dateDebut,
                dateFin,
                bienImmobilierId,
                cancellationToken);

            return Ok(rapport);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private bool TryGetIdentite(out Guid societeId)
    {
        societeId = Guid.Empty;

        var valeur =
            User.FindFirst("SocieteId")?.Value ??
            User.FindFirst("societeId")?.Value;

        return Guid.TryParse(valeur, out societeId);
    }
}