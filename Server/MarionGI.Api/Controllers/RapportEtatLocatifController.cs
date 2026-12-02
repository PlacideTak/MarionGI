using System.Security.Claims;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Rapports.Read")]
public class RapportEtatLocatifController : ControllerBase
{
    private readonly IRapportEtatLocatifService _rapportService;
    private readonly IRapportPdfService _rapportPdfService;
    private readonly MarionDbContext _context;
    private readonly ILogger<RapportEtatLocatifController> _logger;

    public RapportEtatLocatifController(
        IRapportEtatLocatifService rapportService,
        IRapportPdfService rapportPdfService,
        MarionDbContext context,
        ILogger<RapportEtatLocatifController> logger)
    {
        _rapportService = rapportService;
        _rapportPdfService = rapportPdfService;
        _context = context;
        _logger = logger;
    }

    // ============================================================
    // GÉNÉRER LES DONNÉES DU RAPPORT
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> GenererRapport(
        [FromQuery] DateTime? dateRapport,
        CancellationToken cancellationToken)
    {
        var date = dateRapport?.Date ?? DateTime.Today;

        var societeId = await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            return Forbid();
        }

        try
        {
            var rapport = await _rapportService.GenererRapportAsync(
                societeId.Value,
                date,
                cancellationToken);

            return Ok(rapport);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    // ============================================================
    // RÉCUPÉRER LES DONNÉES DU RAPPORT POUR ANGULAR
    // ============================================================

    [HttpGet("donnees")]
    public async Task<IActionResult> ObtenirDonneesRapport(
        [FromQuery] DateTime? dateRapport,
        CancellationToken cancellationToken)
    {
        var date = dateRapport?.Date ?? DateTime.Today;

        var societeId = await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            return Forbid();
        }

        try
        {
            var rapport = await _rapportService.GenererRapportAsync(
                societeId.Value,
                date,
                cancellationToken);

            return Ok(rapport);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    // ============================================================
    // EXPORTER LE RAPPORT EN PDF
    // ============================================================

    [HttpGet("pdf")]
    public async Task<IActionResult> ExporterRapportPdf(
        [FromQuery] DateTime? dateRapport,
        CancellationToken cancellationToken)
    {
        var date = dateRapport?.Date ?? DateTime.Today;

        var societeId = await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            return Forbid();
        }

        try
        {
            // Génération des données depuis la base de données.
            // Les données ne proviennent pas du navigateur Angular.
            var rapport = await _rapportService.GenererRapportAsync(
                societeId.Value,
                date,
                cancellationToken);

            // Génération du document PDF.
            var pdfBytes =
                _rapportPdfService.GenererRapportEtatLocatifPdf(
                    rapport);

            var nomFichier =
                $"Etat_Locatif_{date:yyyyMMdd}.pdf";

            return File(
                pdfBytes,
                "application/pdf",
                nomFichier);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la génération du PDF de l'état locatif pour la société {SocieteId}.",
                societeId.Value);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "Une erreur est survenue lors de la génération du rapport PDF."
                });
        }
    }

    // ============================================================
    // IDENTIFICATION DE L'UTILISATEUR CONNECTÉ
    // ============================================================

    private Guid? GetCurrentUserId()
    {
        var value =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("Id")?.Value;

        return Guid.TryParse(value, out var utilisateurId)
            ? utilisateurId
            : null;
    }

    // ============================================================
    // RÉCUPÉRER LA SOCIÉTÉ DE L'UTILISATEUR
    // ============================================================

    private async Task<Guid?> GetSocieteIdUtilisateurConnecteAsync()
    {
        var utilisateurId = GetCurrentUserId();

        if (!utilisateurId.HasValue)
        {
            return null;
        }

        var utilisateur = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u =>
                u.Id == utilisateurId.Value &&
                !u.EstSupprime &&
                u.Statut)
            .Select(u => new
            {
                u.SocieteId
            })
            .FirstOrDefaultAsync();

        return utilisateur?.SocieteId;
    }
}
