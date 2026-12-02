using System.Security.Claims;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Infrastructure.Pdf;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "Rapports.Read")]
public class RapportRentabiliteController : ControllerBase
{
    private readonly IRapportRentabiliteService _rapportService;
    private readonly IRapportPdfService _rapportPdfService;
    private readonly MarionDbContext _context;

    public RapportRentabiliteController(
        IRapportRentabiliteService rapportService,
        IRapportPdfService rapportPdfService,
        MarionDbContext context)
    {
        _rapportService = rapportService;
        _rapportPdfService = rapportPdfService;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GenererRapport(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        if (dateDebut == default || dateFin == default)
        {
            return BadRequest(new
            {
                message = "Les dates de début et de fin sont obligatoires."
            });
        }

        if (dateFin.Date < dateDebut.Date)
        {
            return BadRequest(new
            {
                message = "La date de fin doit être supérieure ou égale à la date de début."
            });
        }

        var societeId = await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            return Forbid();
        }

        try
        {
            var rapport = await _rapportService.GenererRapportAsync(
                societeId.Value,
                dateDebut,
                dateFin,
                cancellationToken);

            var pdf = _rapportPdfService.GenererRapportRentabilitePdf(
                rapport);

            var nomFichier =
                $"RapportRentabilite_{dateDebut:yyyy-MM-dd}_{dateFin:yyyy-MM-dd}.pdf";

            return File(
                pdf,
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
    }


    [HttpGet("donnees")]
    public async Task<IActionResult> ObtenirDonneesRapport(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        if (dateDebut == default || dateFin == default)
        {
            return BadRequest(new
            {
                message = "Les dates de début et de fin sont obligatoires."
            });
        }

        if (dateFin.Date < dateDebut.Date)
        {
            return BadRequest(new
            {
                message = "La date de fin doit être supérieure ou égale à la date de début."
            });
        }

        var societeId = await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue || societeId.Value == Guid.Empty)
        {
            return Forbid();
        }

        try
        {
            var rapport = await _rapportService.GenererRapportAsync(
                societeId.Value,
                dateDebut,
                dateFin,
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
