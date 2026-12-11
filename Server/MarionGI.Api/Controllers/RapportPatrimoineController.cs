using MarionGI.Application.Interfaces.Rapports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Rapports.Read")]
public class RapportPatrimoineController : ControllerBase
{
    private readonly IRapportPatrimoineService _service;
    private readonly IRapportPdfService _rapportPdfService;

    public RapportPatrimoineController(
        IRapportPatrimoineService service,
        IRapportPdfService rapportPdfService)
    {
        _service = service;
        _rapportPdfService = rapportPdfService;
    }

    // =========================================================
    // DONNÉES DU RAPPORT
    // =========================================================

    [HttpGet("donnees")]
    public async Task<IActionResult> GenererRapport(
        CancellationToken cancellationToken)
    {
        var societeId = RecupererSocieteId();

        if (societeId == null)
            return Forbid();

        var rapport = await _service.GenererRapportAsync(
            societeId.Value,
            cancellationToken);

        return Ok(rapport);
    }

    // =========================================================
    // GÉNÉRATION PDF
    // =========================================================

    [HttpGet("pdf")]
    public async Task<IActionResult> TelechargerPdf(
        CancellationToken cancellationToken)
    {
        var societeId = RecupererSocieteId();

        if (societeId == null)
            return Forbid();

        var rapport = await _service.GenererRapportAsync(
            societeId.Value,
            cancellationToken);

        var pdf = _rapportPdfService.GenererRapportPatrimoinePdf(
            rapport);

        var nomFichier =
            $"Rapport_Patrimoine_{rapport.DateReference:yyyyMMdd}.pdf";

        return File(
            pdf,
            "application/pdf",
            nomFichier);
    }

    // =========================================================
    // RÉCUPÉRATION SOCIÉTÉ
    // =========================================================

    private Guid? RecupererSocieteId()
    {
        var valeur =
            User.FindFirst("SocieteId")?.Value
            ?? User.FindFirst("societeId")?.Value;

        if (!Guid.TryParse(valeur, out var societeId)
            || societeId == Guid.Empty)
        {
            return null;
        }

        return societeId;
    }
}
