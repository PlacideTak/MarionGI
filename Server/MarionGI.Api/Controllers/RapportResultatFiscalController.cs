using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces.Rapports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MarionGI.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Policy = "Rapports.Read")]
public class RapportResultatFiscalController : ControllerBase
{
    private readonly IRapportResultatFiscalService _rapportService;
    private readonly IRapportPdfService _rapportPdfService;

    public RapportResultatFiscalController(
        IRapportResultatFiscalService rapportService,
        IRapportPdfService rapportPdfService)
    {
        _rapportService = rapportService
            ?? throw new ArgumentNullException(nameof(rapportService));

        _rapportPdfService = rapportPdfService
            ?? throw new ArgumentNullException(nameof(rapportPdfService));
    }

    /// <summary>
    /// Génère les données du rapport du résultat immobilier après fiscalité.
    /// </summary>
    [HttpGet("donnees")]
    [ProducesResponseType(
        typeof(RapportResultatFiscalDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RapportResultatFiscalDto>> GenererRapport(
        [FromQuery] Guid societeId,
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        if (societeId == Guid.Empty)
        {
            return BadRequest(
                "L'identifiant de la société est obligatoire.");
        }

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

        var rapport = await _rapportService.GenererRapportAsync(
            societeId,
            dateDebut,
            dateFin,
            cancellationToken);

        return Ok(rapport);
    }

    /// <summary>
    /// Télécharge le rapport du résultat immobilier après fiscalité au format PDF.
    /// </summary>
    [HttpGet("pdf")]
    [ProducesResponseType(
        typeof(FileContentResult),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> TelechargerRapportResultatFiscalPdf(
        [FromQuery] Guid societeId,
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        if (societeId == Guid.Empty)
        {
            return BadRequest(
                "L'identifiant de la société est obligatoire.");
        }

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

        var rapport = await _rapportService.GenererRapportAsync(
            societeId,
            dateDebut,
            dateFin,
            cancellationToken);

        var pdf = _rapportPdfService.GenererRapportResultatFiscalPdf(
            rapport);

        return File(
            pdf,
            "application/pdf",
            $"Rapport_Resultat_Fiscal_{dateDebut:yyyyMMdd}_{dateFin:yyyyMMdd}.pdf");
    }
}
