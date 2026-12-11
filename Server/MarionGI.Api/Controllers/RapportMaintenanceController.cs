using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces.Rapports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Rapports.Read")]
public class RapportMaintenanceController : ControllerBase
{
    private readonly IRapportMaintenanceService _service;
    private readonly IRapportPdfService _rapportPdfService;

    public RapportMaintenanceController(
        IRapportMaintenanceService service,
        IRapportPdfService rapportPdfService)
    {
        _service = service;
        _rapportPdfService = rapportPdfService;
    }

    // =========================================================
    // RAPPORT DE MAINTENANCE - DONNÉES
    // =========================================================

    [HttpGet("donnees")]
    [ProducesResponseType(
        typeof(RapportMaintenanceDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RapportMaintenanceDto>>
        GenererRapport(
            [FromQuery] DateTime dateDebut,
            [FromQuery] DateTime dateFin,
            CancellationToken cancellationToken)
    {
        if (!TryObtenirSocieteId(out Guid societeId))
            return Forbid();

        if (!DatesValides(dateDebut, dateFin))
            return BadRequest(
                "Les dates sont invalides ou la date de début est postérieure à la date de fin.");

        try
        {
            var rapport = await _service.GenererRapportAsync(
                societeId,
                dateDebut.Date,
                dateFin.Date,
                cancellationToken);

            return Ok(rapport);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // =========================================================
    // RAPPORT DE MAINTENANCE - PDF
    // =========================================================

    [HttpGet("pdf")]
    [ProducesResponseType(
        typeof(FileContentResult),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GenererRapportPdf(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        if (!TryObtenirSocieteId(out Guid societeId))
            return Forbid();

        if (!DatesValides(dateDebut, dateFin))
            return BadRequest(
                "Les dates sont invalides ou la date de début est postérieure à la date de fin.");

        try
        {
            // Récupération des mêmes données que le rapport affiché
            var rapport = await _service.GenererRapportAsync(
                societeId,
                dateDebut.Date,
                dateFin.Date,
                cancellationToken);

            // Appel du générateur PDF spécialisé
            byte[] pdf =
                _rapportPdfService.GenererRapportMaintenancePdf(rapport);

            string nomFichier =
                $"Rapport_Maintenance_{dateDebut:yyyyMMdd}_{dateFin:yyyyMMdd}.pdf";

            return File(
                pdf,
                "application/pdf",
                nomFichier);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // =========================================================
    // MÉTHODES PRIVÉES
    // =========================================================

    private bool TryObtenirSocieteId(out Guid societeId)
    {
        var valeur =
            User.FindFirst("SocieteId")?.Value ??
            User.FindFirst("societeId")?.Value;

        return Guid.TryParse(valeur, out societeId) &&
               societeId != Guid.Empty;
    }

    private static bool DatesValides(
        DateTime dateDebut,
        DateTime dateFin)
    {
        return dateDebut != default &&
               dateFin != default &&
               dateDebut.Date <= dateFin.Date;
    }
}
