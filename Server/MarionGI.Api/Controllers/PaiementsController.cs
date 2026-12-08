using System.Data;
using System.IO.Compression;
using System.Security.Claims;
using System.Security.Cryptography;
using MarionGI.Api.PaiementProvider;
using MarionGI.Application.Dtos;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Infrastructure.Pdf;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaiementsController : ControllerBase
{
    private readonly MarionDbContext _context;
    private readonly IQuittancePdfService _pdfService;
    private readonly IConfiguration _configuration;
    private readonly ITimeLimitedDataProtector _retourProtector;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<PaiementsController> _logger;

    private static readonly TimeSpan DureeValiditeJetonRetour =
        TimeSpan.FromMinutes(30);

    public PaiementsController(
        MarionDbContext context,
        IQuittancePdfService pdfService,
        IConfiguration configuration,
        IDataProtectionProvider dataProtectionProvider, IWebHostEnvironment environment, ILogger<PaiementsController> logger)
    {
        _context = context;
        _pdfService = pdfService;
        _configuration = configuration;

        _retourProtector = dataProtectionProvider
            .CreateProtector("MarionGI.Paiements.Confirmation.v1")
            .ToTimeLimitedDataProtector();
        _environment = environment;
        _logger = logger;
    }

    // ============================================================
    // 1. INITIER UN PAIEMENT MOBILE MONEY
    // ============================================================

    [HttpPost("initier")]
    [Authorize(Roles =
        $"{nameof(RoleUtilisateur.Locataire)}," +
        $"{nameof(RoleUtilisateur.Administrateur)}," +
        $"{nameof(RoleUtilisateur.Gestionnaire)}")]
    public async Task<IActionResult> InitierPaiement(
        [FromBody] InitierPaiementRequest request,
        [FromServices] IPaiementProvider paiementProvider,
        CancellationToken cancellationToken)
    {
        if (request == null ||
            request.ContratId == Guid.Empty ||
            request.Montant <= 0 ||
            string.IsNullOrWhiteSpace(request.Telephone))
        {
            return BadRequest(new
            {
                Message = "Le contrat, un montant positif et le téléphone sont obligatoires."
            });
        }

        if (!Enum.IsDefined(typeof(TypePaiement), request.TypePaiement))
        {
            return BadRequest(new { Message = "Le type de paiement est invalide." });
        }

        if (request.ModePaiement != ModePaiement.OrangeMoney &&
            request.ModePaiement != ModePaiement.MtnMoney)
        {
            return BadRequest(new
            {
                Message = "Le mode de paiement doit être Orange Money ou MTN Money."
            });
        }

        var utilisateurId = GetCurrentUserId();
        var societeId = await GetSocieteIdUtilisateurConnecteAsync(cancellationToken);

        if (utilisateurId == null || societeId == null)
            return Forbid();

        var estLocataire = User.IsInRole(nameof(RoleUtilisateur.Locataire));

        var contrat = await _context.Contrats
            .AsNoTracking()
            .Include(c => c.Locataire)
            .Include(c => c.UniteLocative)
                .ThenInclude(u => u.BienImmobilier)
            .FirstOrDefaultAsync(c =>
                c.Id == request.ContratId &&
                c.UniteLocative.BienImmobilier.SocieteId == societeId.Value &&
                (!estLocataire || c.LocataireId == utilisateurId.Value) &&
                !c.EstSupprime &&
                !c.UniteLocative.EstSupprime &&
                !c.UniteLocative.BienImmobilier.EstSupprime,
                cancellationToken);

        if (contrat == null)
            return NotFound(new { Message = "Contrat introuvable ou inaccessible." });

        if (contrat.Statut != StatutContrat.Actif)
            return BadRequest(new { Message = "Le contrat n'est pas actif." });

        if (string.IsNullOrWhiteSpace(contrat.Locataire?.Email))
            return BadRequest(new
            {
                Message = "Le locataire doit disposer d'une adresse email valide."
            });

        var erreurFinanciere = ValiderConditionsFinancieres(
            contrat, request.TypePaiement);

        if (erreurFinanciere != null)
            return BadRequest(new { Message = erreurFinanciere });

        if (!MoisEtTypeValides(contrat, request.TypePaiement, request.MoisLoyer))
            return BadRequest(new
            {
                Message = "Un mois valide est obligatoire pour un loyer ou des charges locatives. Il ne doit pas être renseigné pour une caution ou un autre paiement."
            });

        var moisLoyer = request.MoisLoyer.HasValue
            ? NormaliserMoisLoyer(request.MoisLoyer.Value)
            : (DateTime?)null;

        var montantDu = CalculerMontantDu(
            contrat, request.TypePaiement, request.Montant);

        var montantDejaConfirme = await CalculerMontantDejaConfirmeAsync(
            contrat.Id, request.TypePaiement, moisLoyer, cancellationToken);

        var montantRestant = request.TypePaiement == TypePaiement.Autre
            ? (decimal?)null
            : montantDu - montantDejaConfirme;

        if (montantRestant.HasValue && montantRestant.Value <= 0)
            return Conflict(new
            {
                Message = "Le montant exigible est déjà intégralement réglé.",
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme
            });

        if (montantRestant.HasValue && request.Montant > montantRestant.Value)
            return BadRequest(new
            {
                Message = "Le versement dépasse le solde exigible.",
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = montantRestant.Value
            });

        if (await ExistePaiementEnAttenteAsync(
                contrat.Id, request.TypePaiement, moisLoyer, cancellationToken))
        {
            return Conflict(new
            {
                Message = "Un paiement de ce type est déjà en cours pour ce contrat ou cette échéance."
            });
        }

        var maintenant = DateTime.UtcNow;

        var paiement = new Paiement
        {
            Id = Guid.NewGuid(),
            ContratId = contrat.Id,
            TypePaiement = request.TypePaiement,
            ModePaiement = request.ModePaiement,
            MoisLoyer = moisLoyer,
            MontantDu = montantDu,
            Montant = request.Montant,

            // Ces sommes ne sont encaissées qu'après confirmation.
            MontantLoyerEncaisse = 0m,
            MontantChargesLocativesEncaisse = 0m,

            DatePaiement = maintenant,
            StatutTransaction = StatutTransaction.EnAttente,
            NumeroQuittance = GenererNumeroQuittance(),
            EnregistreParUtilisateurId = utilisateurId.Value,
            DateCreation = maintenant,
            EstSupprime = false
        };

        var tentative = new TentativePaiement
        {
            Id = Guid.NewGuid(),
            PaiementId = paiement.Id,
            ReferenceExterne = Guid.NewGuid().ToString("N"),
            ModePaiement = request.ModePaiement,
            Telephone = request.Telephone.Trim(),
            Statut = StatutTransaction.EnAttente,
            DateInitiation = maintenant,
            DateCreation = maintenant,
            EstSupprime = false
        };

        // Paiement et tentative sont enregistrés atomiquement.
        await using (var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken))
        {
            _context.Paiements.Add(paiement);
            _context.TentativesPaiement.Add(tentative);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var jetonRetour = GenererJetonRetour(paiement.Id);

        var description = ConstruireDescriptionPaiement(
            request.TypePaiement, moisLoyer, paiement.NumeroQuittance);

        try
        {
            var resultat = await paiementProvider.InitierAsync(
                new InitierPaiementContext(
                    PaiementId: paiement.Id,
                    ReferenceExterne: tentative.ReferenceExterne,
                    Montant: paiement.Montant,
                    Telephone: tentative.Telephone,
                    EmailClient: contrat.Locataire.Email.Trim(),
                    NomClient: (contrat.Locataire.Nom + " " +
                                contrat.Locataire.Prenom).Trim(),
                    ModePaiement: paiement.ModePaiement,
                    Description: description,
                    JetonRetour: jetonRetour
                ),
                cancellationToken);

            tentative.TransIdFapshi = resultat.TransIdFapshi;

            if (!resultat.Succes)
            {
                if (string.IsNullOrWhiteSpace(resultat.TransIdFapshi))
                {
                    tentative.Statut = StatutTransaction.Echoue;
                    tentative.MotifEchec = resultat.MessageErreur;

                    paiement.StatutTransaction = StatutTransaction.Echoue;
                    paiement.MotifEchec = resultat.MessageErreur;

                    await _context.SaveChangesAsync(cancellationToken);

                    return BadRequest(new
                    {
                        Message = resultat.MessageErreur ??
                            "Impossible d'initialiser le paiement.",
                        PaiementId = paiement.Id,
                        Statut = paiement.StatutTransaction.ToString()
                    });
                }

                // Un identifiant Fapshi existe : résultat incertain.
                // On conserve le paiement en attente.
                tentative.MotifEchec =
                    "Initialisation incertaine. Vérification Fapshi nécessaire.";

                await _context.SaveChangesAsync(cancellationToken);

                return Accepted(new
                {
                    Message = "La demande a été transmise, mais son résultat doit être vérifié auprès de Fapshi. Ne relancez pas le paiement.",
                    PaiementId = paiement.Id,
                    TentativeId = tentative.Id,
                    Statut = paiement.StatutTransaction.ToString()
                });
            }

            if (string.IsNullOrWhiteSpace(resultat.TransIdFapshi) ||
                string.IsNullOrWhiteSpace(resultat.UrlPaiement))
            {
                tentative.MotifEchec =
                    "Réponse Fapshi incomplète. Vérification nécessaire.";

                await _context.SaveChangesAsync(cancellationToken);

                return Accepted(new
                {
                    Message = "Fapshi a répondu avec des informations incomplètes. Le paiement reste en attente de vérification.",
                    PaiementId = paiement.Id,
                    TentativeId = tentative.Id,
                    Statut = paiement.StatutTransaction.ToString()
                });
            }

            paiement.ReferenceTransactionOperateur = resultat.TransIdFapshi;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                Message = "Paiement initialisé. Redirection vers la page sécurisée Fapshi.",
                PaiementId = paiement.Id,
                TentativeId = tentative.Id,
                paiement.TypePaiement,
                paiement.NumeroQuittance,
                paiement.MoisLoyer,
                paiement.Montant,
                paiement.MontantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = montantRestant.HasValue
                    ? montantRestant.Value - paiement.Montant
                    : (decimal?)null,
                ReferenceExterne = tentative.ReferenceExterne,
                TransIdFapshi = tentative.TransIdFapshi,
                UrlPaiement = resultat.UrlPaiement,
                Statut = paiement.StatutTransaction.ToString()
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Résultat incertain lors de l'initialisation Fapshi. Paiement {PaiementId}, tentative {TentativeId}.",
                paiement.Id, tentative.Id);

            tentative.MotifEchec =
                "Résultat de l'initialisation incertain. Vérification Fapshi nécessaire.";

            await _context.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }


    // ============================================================
    // 2. ENREGISTRER UN PAIEMENT EN ESPÈCES
    // ============================================================

    [HttpPost("especes")]
    [Authorize(Roles = nameof(RoleUtilisateur.Administrateur))]
    public async Task<IActionResult> EnregistrerPaiementEspeces(
        [FromBody] PaiementEspecesRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null ||
            request.ContratId == Guid.Empty ||
            request.Montant <= 0)
        {
            return BadRequest(new
            {
                Message = "Un contrat valide et un montant positif sont obligatoires."
            });
        }

        if (!Enum.IsDefined(typeof(TypePaiement), request.TypePaiement))
        {
            return BadRequest(new
            {
                Message = "Le type de paiement est invalide."
            });
        }

        var utilisateurId = GetCurrentUserId();

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(
            cancellationToken);

        if (utilisateurId == null || societeId == null)
        {
            return Unauthorized(new
            {
                Message = "Impossible d'identifier l'utilisateur ou son propriétaire."
            });
        }

        var contrat = await _context.Contrats
            .Include(c => c.UniteLocative)
                .ThenInclude(u => u.BienImmobilier)
            .FirstOrDefaultAsync(c =>
                c.Id == request.ContratId &&
                !c.EstSupprime &&
                !c.UniteLocative.EstSupprime &&
                !c.UniteLocative.BienImmobilier.EstSupprime &&
                c.UniteLocative.BienImmobilier.SocieteId == societeId.Value,
                cancellationToken);

        if (contrat == null)
        {
            return NotFound(new
            {
                Message = "Contrat introuvable ou inaccessible."
            });
        }

        if (contrat.Statut != StatutContrat.Actif)
        {
            return BadRequest(new
            {
                Message = "Le contrat n'est pas actif."
            });
        }

        var erreurFinanciere = ValiderConditionsFinancieres(
            contrat,
            request.TypePaiement);

        if (erreurFinanciere != null)
        {
            return BadRequest(new
            {
                Message = erreurFinanciere
            });
        }

        if (!MoisEtTypeValides(
                contrat,
                request.TypePaiement,
                request.MoisLoyer))
        {
            return BadRequest(new
            {
                Message = "Un mois valide est obligatoire pour un loyer ou des charges locatives. Il ne doit pas être renseigné pour une caution ou un autre paiement."
            });
        }

        var moisLoyer = request.MoisLoyer.HasValue
            ? NormaliserMoisLoyer(request.MoisLoyer.Value)
            : (DateTime?)null;

        var montantDu = CalculerMontantDu(
            contrat,
            request.TypePaiement,
            request.Montant);

        var montantDejaConfirme =
            await CalculerMontantDejaConfirmeAsync(
                contrat.Id,
                request.TypePaiement,
                moisLoyer,
                cancellationToken);

        var montantRestant = request.TypePaiement == TypePaiement.Autre
            ? (decimal?)null
            : montantDu - montantDejaConfirme;

        if (montantRestant.HasValue &&
            (montantRestant.Value <= 0 ||
             request.Montant > montantRestant.Value))
        {
            return Conflict(new
            {
                Message = montantRestant.Value <= 0
                    ? "Le montant exigible pour ce type de paiement est déjà intégralement réglé."
                    : "Le versement dépasse le solde exigible.",
                TypePaiement = request.TypePaiement,
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = Math.Max(0m, montantRestant.Value)
            });
        }

        var paiementEnAttente = await ExistePaiementEnAttenteAsync(
            contrat.Id,
            request.TypePaiement,
            moisLoyer,
            cancellationToken);

        if (paiementEnAttente)
        {
            return Conflict(new
            {
                Message = "Une transaction Mobile Money de ce type est déjà en cours pour ce contrat ou cette échéance."
            });
        }

        var maintenant = DateTime.UtcNow;

        var paiement = new Paiement
        {
            Id = Guid.NewGuid(),
            ContratId = contrat.Id,
            TypePaiement = request.TypePaiement,
            MoisLoyer = moisLoyer,
            MontantDu = montantDu,
            Montant = request.Montant,

            MontantLoyerEncaisse =
                request.TypePaiement == TypePaiement.Loyer
                    ? request.Montant
                    : 0m,

            MontantChargesLocativesEncaisse =
                request.TypePaiement == TypePaiement.ChargesLocatives
                    ? request.Montant
                    : 0m,

            DatePaiement = maintenant,
            DateConfirmation = maintenant,
            ModePaiement = ModePaiement.Especes,
            StatutTransaction = StatutTransaction.Confirme,
            NumeroQuittance = GenererNumeroQuittance(),
            EnregistreParUtilisateurId = utilisateurId.Value,
            DateCreation = maintenant,
            EstSupprime = false
        };

        _context.Paiements.Add(paiement);

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Paiement en espèces enregistré.",
            paiement.Id,
            paiement.TypePaiement,
            paiement.NumeroQuittance,
            paiement.MoisLoyer,
            paiement.Montant,
            paiement.MontantLoyerEncaisse,
            paiement.MontantChargesLocativesEncaisse,
            paiement.MontantDu,
            MontantDejaConfirme = montantDejaConfirme + paiement.Montant,
            MontantRestant = montantRestant.HasValue
                ? Math.Max(0m, montantRestant.Value - paiement.Montant)
                : (decimal?)null,
            paiement.DatePaiement,
            paiement.DateConfirmation,
            Statut = paiement.StatutTransaction.ToString()
        });
    }

    [HttpGet("solde")]
    [Authorize(Roles =
    $"{nameof(RoleUtilisateur.Locataire)}," +
    $"{nameof(RoleUtilisateur.Administrateur)}," +
    $"{nameof(RoleUtilisateur.Gestionnaire)}")]
    public async Task<IActionResult> GetSoldePaiement(
    [FromQuery] Guid contratId,
    [FromQuery] TypePaiement typePaiement,
    [FromQuery] DateTime? moisLoyer,
    CancellationToken cancellationToken)
    {
        if (contratId == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "Le contrat est obligatoire."
            });
        }

        if (!Enum.IsDefined(typeof(TypePaiement), typePaiement))
        {
            return BadRequest(new
            {
                Message = "Le type de paiement est invalide."
            });
        }

        var utilisateurId = GetCurrentUserId();

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(
            cancellationToken);

        if (utilisateurId == null || societeId == null)
        {
            return Forbid();
        }

        var estLocataire = User.IsInRole(
            nameof(RoleUtilisateur.Locataire));

        var contrat = await _context.Contrats
            .AsNoTracking()
            .Include(c => c.UniteLocative)
                .ThenInclude(u => u.BienImmobilier)
            .FirstOrDefaultAsync(c =>
                c.Id == contratId &&
                c.UniteLocative.BienImmobilier.SocieteId == societeId.Value &&
                (!estLocataire || c.LocataireId == utilisateurId.Value) &&
                !c.EstSupprime &&
                !c.UniteLocative.EstSupprime &&
                !c.UniteLocative.BienImmobilier.EstSupprime,
                cancellationToken);

        if (contrat == null)
        {
            return NotFound(new
            {
                Message = "Contrat introuvable ou inaccessible."
            });
        }

        var erreurFinanciere = ValiderConditionsFinancieres(contrat, typePaiement);

        if (erreurFinanciere != null)
        {
            return BadRequest(new { Message = erreurFinanciere });
        }

        if (contrat.Statut != StatutContrat.Actif)
        {
            return BadRequest(new
            {
                Message = "Le contrat n'est pas actif."
            });
        }

        if (typePaiement == TypePaiement.Autre)
        {
            return BadRequest(new
            {
                Message = "Le calcul de solde n'est pas applicable au type Autre. Le montant doit être défini pour chaque opération."
            });
        }

        if (!MoisEtTypeValides(
                contrat,
                typePaiement,
                moisLoyer))
        {
            return BadRequest(new
            {
                Message = "Le mois est invalide pour ce type de paiement."
            });
        }

        var moisNormalise = moisLoyer.HasValue
            ? NormaliserMoisLoyer(moisLoyer.Value)
            : (DateTime?)null;

        var montantDu = CalculerMontantDu(
            contrat,
            typePaiement,
            0m);

        var montantDejaConfirme =
            await CalculerMontantDejaConfirmeAsync(
                contrat.Id,
                typePaiement,
                moisNormalise,
                cancellationToken);

        var soldeRestant = Math.Max(
            0m,
            montantDu - montantDejaConfirme);

        return Ok(new
        {
            ContratId = contrat.Id,
            TypePaiement = typePaiement,
            MoisLoyer = moisNormalise,
            MontantDu = montantDu,
            MontantDejaConfirme = montantDejaConfirme,
            SoldeRestant = soldeRestant
        });
    }
    
    // ============================================================
    // 3. CONSULTER LE STATUT D'UN PAIEMENT
    // ============================================================

    [HttpGet("{id:guid}/statut")]
    [Authorize(Roles =
        nameof(RoleUtilisateur.Administrateur) + "," +
        nameof(RoleUtilisateur.Gestionnaire) + "," +
        nameof(RoleUtilisateur.Locataire))]
    public async Task<IActionResult> GetStatut(
        Guid id,
        CancellationToken cancellationToken)
    {
        var paiement = await GetPaiementAccessibleAsync(
            id,
            cancellationToken);

        if (paiement == null)
        {
            return NotFound(new
            {
                Message = "Paiement introuvable ou inaccessible."
            });
        }

        decimal? montantConfirme = null;
        decimal? montantRestant = null;

        if (paiement.TypePaiement != TypePaiement.Autre)
        {
            montantConfirme = await CalculerMontantDejaConfirmeAsync(
                paiement.ContratId,
                paiement.TypePaiement,
                paiement.MoisLoyer,
                cancellationToken);

            montantRestant = Math.Max(
                0m,
                paiement.MontantDu - montantConfirme.Value);
        }

        return Ok(new
        {
            paiement.Id,
            paiement.ContratId,
            paiement.TypePaiement,
            paiement.NumeroQuittance,
            paiement.MoisLoyer,
            paiement.Montant,
            paiement.MontantLoyerEncaisse,
            paiement.MontantChargesLocativesEncaisse,
            paiement.MontantDu,
            MontantTotalConfirme = montantConfirme,
            MontantRestant = montantRestant,
            paiement.ModePaiement,
            paiement.StatutTransaction,
            paiement.DatePaiement,
            paiement.DateConfirmation,
            paiement.ReferenceTransactionOperateur,
            paiement.FraisTransaction,
            paiement.MotifEchec,
            paiement.Observations
        });
    }

    // ============================================================
    // 4. TÉLÉCHARGER UNE QUITTANCE
    // ============================================================

    [HttpGet("{id:guid}/quittance")]
    [Authorize(Roles =
        nameof(RoleUtilisateur.Administrateur) + "," +
        nameof(RoleUtilisateur.Gestionnaire) + "," +
        nameof(RoleUtilisateur.Locataire))]
    public async Task<IActionResult> TelechargerQuittance(
        Guid id,
        CancellationToken cancellationToken)
    {
        var paiement = await GetPaiementAccessibleAsync(
            id,
            cancellationToken,
            inclureRelations: true);

        if (paiement == null)
        {
            return NotFound(new
            {
                Message = "Paiement introuvable ou inaccessible."
            });
        }

        if (paiement.StatutTransaction != StatutTransaction.Confirme)
        {
            return BadRequest(new
            {
                Message = "Une quittance ne peut être générée que pour un paiement confirmé."
            });
        }

        var pdf = _pdfService.GenererQuittance(paiement);

        return File(
            pdf,
            "application/pdf",
            $"Quittance_{paiement.NumeroQuittance}.pdf");
    }

    // ============================================================
    // 5. LISTE DES PAIEMENTS
    // ============================================================

    [HttpGet]
    [Authorize(Roles =
        nameof(RoleUtilisateur.Administrateur) + "," +
        nameof(RoleUtilisateur.Gestionnaire) + "," +
        nameof(RoleUtilisateur.Locataire))]
    public async Task<IActionResult> GetPaiements(
        CancellationToken cancellationToken)
    {
        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                !p.EstSupprime &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime);

        if (User.IsInRole(nameof(RoleUtilisateur.Locataire)))
        {
            var utilisateurId = GetCurrentUserId();

            if (utilisateurId == null)
            {
                return Unauthorized();
            }

            query = query.Where(p =>
                p.Contrat.LocataireId == utilisateurId.Value);
        }
        else
        {
            var societeId = await GetSocieteIdUtilisateurConnecteAsync(
                cancellationToken);

            if (societeId == null)
            {
                return Unauthorized();
            }

            query = query.Where(p =>
                p.Contrat.UniteLocative.BienImmobilier.SocieteId ==
                societeId.Value);
        }

        var paiements = await query
            .OrderByDescending(p => p.MoisLoyer)
            .ThenByDescending(p => p.DatePaiement)
            .Select(p => new PaiementListItemDto
            {
                Id = p.Id,
                ContratId = p.ContratId,
                DatePaiement = p.DatePaiement,
                DateConfirmation = p.DateConfirmation,
                TypePaiement = p.TypePaiement,
                MoisLoyer = p.MoisLoyer,
                Montant = p.Montant,
                MontantLoyerEncaisse = p.MontantLoyerEncaisse,
                MontantChargesLocativesEncaisse =
                    p.MontantChargesLocativesEncaisse,
                MontantDu = p.MontantDu,
                Mode = p.ModePaiement,
                Statut = p.StatutTransaction,
                NumeroQuittance = p.NumeroQuittance,
                ReferenceTransactionOperateur =
                    p.ReferenceTransactionOperateur,
                FraisTransaction = p.FraisTransaction,
                MotifEchec = p.MotifEchec,
                BienNom = p.Contrat.UniteLocative.BienImmobilier.Nom,
                BienReference =
                    p.Contrat.UniteLocative.BienImmobilier.Reference,
                UniteReference = p.Contrat.UniteLocative.Reference,
                LocataireNom = (
                    p.Contrat.Locataire.Nom + " " +
                    p.Contrat.Locataire.Prenom).Trim()
            })
            .ToListAsync(cancellationToken);

        return Ok(paiements);
    }

    // ============================================================
    // 6. TÉLÉCHARGER TOUTES LES QUITTANCES D'UN CONTRAT
    // ============================================================

    [HttpGet("contrat/{contratId:guid}/toutes-les-quittances")]
    [Authorize(Roles =
        nameof(RoleUtilisateur.Administrateur) + "," +
        nameof(RoleUtilisateur.Gestionnaire) + "," +
        nameof(RoleUtilisateur.Locataire))]
    public async Task<IActionResult> TelechargerToutesLesQuittances(
        Guid contratId,
        CancellationToken cancellationToken)
    {
        if (!await EstContratAccessibleAsync(
                contratId,
                cancellationToken))
        {
            return NotFound(new
            {
                Message = "Contrat introuvable ou inaccessible."
            });
        }

        var paiements = await _context.Paiements
            .Include(p => p.Contrat)
                .ThenInclude(c => c.Locataire)
            .Include(p => p.Contrat)
                .ThenInclude(c => c.UniteLocative)
                    .ThenInclude(u => u.BienImmobilier)
            .Where(p =>
                p.ContratId == contratId &&
                p.StatutTransaction == StatutTransaction.Confirme &&
                !p.EstSupprime &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime)
            .OrderBy(p => p.MoisLoyer)
            .ThenBy(p => p.DatePaiement)
            .ToListAsync(cancellationToken);

        if (paiements.Count == 0)
        {
            return NotFound(new
            {
                Message = "Aucun paiement confirmé trouvé pour ce contrat."
            });
        }

        await using var memoryStream = new MemoryStream();

        using (var archive = new ZipArchive(
            memoryStream,
            ZipArchiveMode.Create,
            leaveOpen: true))
        {
            foreach (var paiement in paiements)
            {
                var pdf = _pdfService.GenererQuittance(paiement);

                var entry = archive.CreateEntry(
                    $"Quittance_{paiement.NumeroQuittance}.pdf");

                await using var entryStream = entry.Open();

                await entryStream.WriteAsync(
                    pdf.AsMemory(),
                    cancellationToken);
            }
        }

        return File(
            memoryStream.ToArray(),
            "application/zip",
            $"Quittances_Contrat_{contratId}.zip");
    }

    // ============================================================
    // 7. RETOUR APRÈS PAIEMENT FAPSHI
    // ============================================================

    [HttpGet("retour")]
    [AllowAnonymous]
    public async Task<IActionResult> RetourPaiement(
        [FromQuery] Guid paiementId,
        [FromQuery] string? jeton,
        [FromServices] IPaiementProvider paiementProvider,
        CancellationToken cancellationToken)
    {
        // 1. Valider le jeton avant toute consultation du paiement.
        if (!ValiderJetonRetour(paiementId, jeton))
        {
            return Unauthorized(new
            {
                Message = "Le lien de confirmation est invalide ou a expiré."
            });
        }

        var paiement = await _context.Paiements
            .AsNoTracking()
            .Include(p => p.Contrat)
                .ThenInclude(c => c.Locataire)
            .FirstOrDefaultAsync(
                p => p.Id == paiementId && !p.EstSupprime,
                cancellationToken);

        if (paiement == null)
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        // 2. Idempotence : ne pas retraiter un paiement finalisé.
        if (paiement.StatutTransaction != StatutTransaction.EnAttente)
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        // 3. Retrouver la dernière tentative encore en attente.
        var tentative = await _context.TentativesPaiement
            .AsNoTracking()
            .Where(t =>
                t.PaiementId == paiementId &&
                !t.EstSupprime &&
                t.Statut == StatutTransaction.EnAttente)
            .OrderByDescending(t => t.DateInitiation)
            .FirstOrDefaultAsync(cancellationToken);

        string? reference;

        if (tentative != null)
        {
            // Une tentative existe : son identifiant Fapshi
            // est indispensable pour vérifier son statut.
            reference = tentative.TransIdFapshi;

            if (string.IsNullOrWhiteSpace(reference))
            {
                return RedirigerVersConfirmation(paiementId, jeton!);
            }
        }
        else
        {
            // Compatibilité avec les anciens paiements
            // créés avant l'introduction de TentativePaiement.
            reference = paiement.ReferenceTransactionOperateur;

            if (string.IsNullOrWhiteSpace(reference))
            {
                return RedirigerVersConfirmation(paiementId, jeton!);
            }
        }

        // 4. Fonction locale pour enregistrer un échec.
        async Task MarquerTentativeEchoueeAsync(string motif)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var paiementAActualiser = await _context.Paiements
                .FirstOrDefaultAsync(
                    p => p.Id == paiementId && !p.EstSupprime,
                    cancellationToken);

            if (paiementAActualiser == null ||
                paiementAActualiser.StatutTransaction !=
                    StatutTransaction.EnAttente)
            {
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            if (tentative != null)
            {
                var tentativeAActualiser =
                    await _context.TentativesPaiement
                        .FirstOrDefaultAsync(
                            t => t.Id == tentative.Id &&
                                 !t.EstSupprime,
                            cancellationToken);

                if (tentativeAActualiser == null ||
                    tentativeAActualiser.Statut !=
                        StatutTransaction.EnAttente)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return;
                }

                tentativeAActualiser.Statut =
                    StatutTransaction.Echoue;

                tentativeAActualiser.MotifEchec = motif;
            }

            // Ne faire échouer l'occurrence que s'il
            // ne reste aucune autre tentative en attente.
            var autreTentativeEnAttente =
                await _context.TentativesPaiement.AnyAsync(
                    t =>
                        t.PaiementId == paiementId &&
                        !t.EstSupprime &&
                        t.Statut == StatutTransaction.EnAttente &&
                        (tentative == null || t.Id != tentative.Id),
                    cancellationToken);

            if (!autreTentativeEnAttente)
            {
                paiementAActualiser.StatutTransaction =
                    StatutTransaction.Echoue;

                paiementAActualiser.MotifEchec = motif;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // 5. Vérification du statut auprès de Fapshi.
        VerificationPaiementResult verification;

        try
        {
            verification = await paiementProvider.VerifierAsync(
                reference,
                cancellationToken);
        }
        catch (Exception ex)
            when (ex is not OperationCanceledException)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la vérification Fapshi. Paiement : {PaiementId}, tentative : {TentativeId}.",
                paiementId,
                tentative?.Id);

            // Une indisponibilité temporaire ne constitue
            // pas une preuve d'échec de la transaction.
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        if (!verification.Succes)
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        var statut = verification.Statut?
            .Trim()
            .ToUpperInvariant();

        // 6. Transaction réussie selon Fapshi.

        if (statut == "SUCCESSFUL")
        {
            // Une transaction réussie doit impérativement être vérifiée.
            // Une incohérence ne constitue jamais une preuve d'échec.

            if (!verification.Montant.HasValue ||
                string.IsNullOrWhiteSpace(verification.Devise))
            {
                _logger.LogWarning(
                    "Transaction Fapshi SUCCESSFUL avec données financières incomplètes. Paiement {PaiementId}.",
                    paiementId);

                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            if (verification.Montant.Value != paiement.Montant ||
                !string.Equals(
                    verification.Devise.Trim(),
                    "XAF",
                    StringComparison.OrdinalIgnoreCase))
            {
                var motif = verification.Montant.Value != paiement.Montant
                    ? $"ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL, mais le montant reçu ({verification.Montant.Value}) diffère du montant attendu ({paiement.Montant})."
                    : $"ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL avec une devise inattendue ({verification.Devise}).";

                _logger.LogCritical(
                    "Transaction Fapshi réussie avec incohérence financière. Paiement {PaiementId}, référence {Reference}, montant attendu {MontantAttendu}, montant reçu {MontantRecu}, devise {Devise}.",
                    paiementId,
                    reference,
                    paiement.Montant,
                    verification.Montant.Value,
                    verification.Devise);

                await using var anomalieTransaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);

                var paiementAnomalie = await _context.Paiements
                    .FirstOrDefaultAsync(
                        p => p.Id == paiementId && !p.EstSupprime,
                        cancellationToken);

                if (paiementAnomalie != null &&
                    paiementAnomalie.StatutTransaction == StatutTransaction.EnAttente)
                {
                    paiementAnomalie.MotifEchec = motif;

                    if (tentative != null)
                    {
                        var tentativeAnomalie =
                            await _context.TentativesPaiement.FirstOrDefaultAsync(
                                t => t.Id == tentative.Id && !t.EstSupprime,
                                cancellationToken);

                        if (tentativeAnomalie != null)
                            tentativeAnomalie.MotifEchec = motif;
                    }

                    await _context.SaveChangesAsync(cancellationToken);
                }

                await anomalieTransaction.CommitAsync(cancellationToken);

                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            // Montant et devise conformes : confirmation normale.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var paiementAConfirmer = await _context.Paiements
                .Include(p => p.Contrat)
                    .ThenInclude(c => c.Locataire)
                .FirstOrDefaultAsync(
                    p => p.Id == paiementId && !p.EstSupprime,
                    cancellationToken);

            if (paiementAConfirmer == null ||
                paiementAConfirmer.StatutTransaction != StatutTransaction.EnAttente)
            {
                await transaction.RollbackAsync(cancellationToken);
                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            TentativePaiement? tentativeAConfirmer = null;

            if (tentative != null)
            {
                tentativeAConfirmer = await _context.TentativesPaiement
                    .FirstOrDefaultAsync(
                        t => t.Id == tentative.Id && !t.EstSupprime,
                        cancellationToken);

                if (tentativeAConfirmer == null ||
                    tentativeAConfirmer.Statut != StatutTransaction.EnAttente)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return RedirigerVersConfirmation(paiementId, jeton!);
                }
            }

            // Vérification du plafond exigible.
            // Si le paiement est SUCCESSFUL mais dépasse le solde,
            // il doit rester en attente de réconciliation.
            if (paiementAConfirmer.TypePaiement != null &&
                paiementAConfirmer.TypePaiement != TypePaiement.Autre)
            {
                var dejaConfirme = await CalculerMontantDejaConfirmeAsync(
                    paiementAConfirmer.ContratId,
                    paiementAConfirmer.TypePaiement.Value,
                    paiementAConfirmer.MoisLoyer,
                    cancellationToken,
                    paiementAConfirmer.Id);

                if (dejaConfirme + paiementAConfirmer.Montant >
                    paiementAConfirmer.MontantDu)
                {
                    var motif =
                        "ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL, mais le paiement dépasse le montant exigible restant.";

                    paiementAConfirmer.MotifEchec = motif;

                    if (tentativeAConfirmer != null)
                        tentativeAConfirmer.MotifEchec = motif;

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogCritical(
                        "Paiement Fapshi réussi dépassant le montant exigible. Paiement {PaiementId}.",
                        paiementId);

                    return RedirigerVersConfirmation(paiementId, jeton!);
                }
            }

            var maintenant = DateTime.UtcNow;

            if (tentativeAConfirmer != null)
            {
                tentativeAConfirmer.Statut = StatutTransaction.Confirme;
                tentativeAConfirmer.DateConfirmation = maintenant;
                tentativeAConfirmer.MotifEchec = null;
            }

            paiementAConfirmer.StatutTransaction = StatutTransaction.Confirme;
            paiementAConfirmer.DateConfirmation = maintenant;
            paiementAConfirmer.DatePaiement = maintenant;
            paiementAConfirmer.MotifEchec = null;

            // Les montants encaissés ne sont renseignés qu'à la confirmation.
            paiementAConfirmer.MontantLoyerEncaisse =
                paiementAConfirmer.TypePaiement == TypePaiement.Loyer
                    ? paiementAConfirmer.Montant
                    : 0m;

            paiementAConfirmer.MontantChargesLocativesEncaisse =
                paiementAConfirmer.TypePaiement == TypePaiement.ChargesLocatives
                    ? paiementAConfirmer.Montant
                    : 0m;

            var notificationExiste = await _context.NotificationsEmails
                .IgnoreQueryFilters()
                .AnyAsync(
                    n => n.PaiementId == paiementAConfirmer.Id,
                    cancellationToken);

            if (!notificationExiste)
            {
                var locataire = paiementAConfirmer.Contrat.Locataire;

                if (!string.IsNullOrWhiteSpace(locataire?.Email))
                {
                    _context.NotificationsEmails.Add(new NotificationEmail
                    {
                        Id = Guid.NewGuid(),
                        PaiementId = paiementAConfirmer.Id,
                        EmailDestinataire = locataire.Email.Trim(),
                        NomDestinataire =
                            $"{locataire.Nom} {locataire.Prenom}".Trim(),
                        Sujet =
                            $"Confirmation de paiement MarionGI - {paiementAConfirmer.NumeroQuittance}",
                        Statut = StatutNotificationEmail.EnAttente,
                        NombreTentatives = 0,
                        DateProchaineTentative = maintenant,
                        DateCreation = maintenant,
                        EstSupprime = false
                    });
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // 12. Transaction échouée ou expirée.
        if (statut == "SUCCESSFUL")
        {
            var resultatConfirmation =
                await ConfirmerPaiementFapshiAsync(
                    paiementId,
                    tentative?.Id,
                    verification,
                    cancellationToken);

            if (resultatConfirmation == ResultatConfirmationFapshi.Anomalie)
            {
                _logger.LogCritical(
                    "Paiement Fapshi SUCCESSFUL en attente de réconciliation. Paiement {PaiementId}, tentative {TentativeId}.",
                    paiementId,
                    tentative?.Id);
            }
        }

        // 13. Retour vers la page Angular.
        return RedirigerVersConfirmation(paiementId, jeton!);
    }


    // ============================================================
    // 8. CONSULTER UNE CONFIRMATION AVEC UN JETON SÉCURISÉ
    // ============================================================

    [HttpGet("{id:guid}/confirmation")]
    [AllowAnonymous]
    public async Task<IActionResult> GetConfirmationPaiement(
        Guid id,
        [FromQuery] string? jeton,
        CancellationToken cancellationToken)
    {
        if (!ValiderJetonRetour(id, jeton))
        {
            return Unauthorized(new
            {
                Message = "Le lien de confirmation est invalide ou a expiré."
            });
        }

        Response.Headers["Cache-Control"] = "no-store, no-cache";
        Response.Headers["Pragma"] = "no-cache";

        var paiement = await _context.Paiements
            .AsNoTracking()
            .Where(p =>
                p.Id == id &&
                !p.EstSupprime &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime)
            .Select(p => new
            {
                p.Id,
                p.ContratId,
                p.TypePaiement,
                p.NumeroQuittance,
                p.MoisLoyer,
                p.Montant,
                p.MontantDu,
                p.ModePaiement,
                p.StatutTransaction,
                p.DatePaiement,
                p.DateConfirmation,
                p.MotifEchec
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (paiement == null)
        {
            return NotFound(new
            {
                Message = "Paiement introuvable."
            });
        }

        decimal? soldeRestant = null;

        if (paiement.TypePaiement != TypePaiement.Autre)
        {
            var montantDejaConfirme =
                await CalculerMontantDejaConfirmeAsync(
                    paiement.ContratId,
                    paiement.TypePaiement,
                    paiement.MoisLoyer,
                    cancellationToken);

            soldeRestant = Math.Max(
                0m,
                paiement.MontantDu - montantDejaConfirme);
        }

        return Ok(new
        {
            paiement.Id,
            paiement.TypePaiement,
            paiement.NumeroQuittance,
            paiement.MoisLoyer,
            paiement.Montant,
            paiement.MontantDu,
            SoldeRestant = soldeRestant,
            Devise = "XAF",
            paiement.ModePaiement,
            StatutTransaction = paiement.StatutTransaction.ToString(),
            paiement.DatePaiement,
            paiement.DateConfirmation,
            paiement.MotifEchec
        });
    }

    // ============================================================
    // 9. REDIRIGER VERS LA PAGE ANGULAR DE CONFIRMATION
    // ============================================================


    private IActionResult RedirigerVersConfirmation(
        Guid paiementId,
        string jeton)
    {
        var baseUrl = _configuration["Frontend:BaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl) ||
            !Uri.TryCreate(
                baseUrl,
                UriKind.Absolute,
                out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
             uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                "La configuration Frontend:BaseUrl doit contenir une URL HTTP ou HTTPS valide.");
        }

        if (_environment.IsProduction() &&
            uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "L'URL Frontend:BaseUrl doit utiliser HTTPS en production.");
        }

        var url =
            $"{baseUrl.TrimEnd('/')}/paiements/confirmation/{paiementId}" +
            $"?jeton={Uri.EscapeDataString(jeton)}";

        return Redirect(url);
    }

    [HttpPost("ressayer")]
    [Authorize(Roles =
    $"{nameof(RoleUtilisateur.Locataire)}," +
    $"{nameof(RoleUtilisateur.Administrateur)}," +
    $"{nameof(RoleUtilisateur.Gestionnaire)}")]
    public async Task<IActionResult> ReessayerPaiement(
    [FromBody] ReessayerPaiementRequest request,
    [FromServices] IPaiementProvider paiementProvider,
    CancellationToken cancellationToken)
    {
        // 1. Validation de la requête.
        if (request == null ||
            request.PaiementId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.Telephone))
        {
            return BadRequest(new
            {
                Message = "Le paiement et le numéro de téléphone sont obligatoires."
            });
        }

        if (request.ModePaiement != ModePaiement.OrangeMoney &&
            request.ModePaiement != ModePaiement.MtnMoney)
        {
            return BadRequest(new
            {
                Message = "Le mode de paiement doit être Orange Money ou MTN Money."
            });
        }

        // 2. Identification de l'utilisateur.
        var utilisateurId = GetCurrentUserId();

        var societeId = await GetSocieteIdUtilisateurConnecteAsync(
            cancellationToken);

        if (utilisateurId == null || societeId == null)
        {
            return Forbid();
        }

        var estLocataire = User.IsInRole(
            nameof(RoleUtilisateur.Locataire));

        var estAdministrateur = User.IsInRole(
            nameof(RoleUtilisateur.Administrateur));

        var estGestionnaire = User.IsInRole(
            nameof(RoleUtilisateur.Gestionnaire));

        if (!estLocataire && !estAdministrateur && !estGestionnaire)
        {
            return Forbid();
        }

        // 3. Récupération du paiement existant.
        var paiement = await _context.Paiements
            .Include(p => p.Contrat)
                .ThenInclude(c => c.Locataire)
            .Include(p => p.Contrat)
                .ThenInclude(c => c.UniteLocative)
                    .ThenInclude(u => u.BienImmobilier)
            .Include(p => p.Tentatives)
            .FirstOrDefaultAsync(p =>
                p.Id == request.PaiementId &&
                !p.EstSupprime &&
                p.Contrat.UniteLocative.BienImmobilier.SocieteId
                    == societeId.Value &&
                (!estLocataire ||
                    p.Contrat.LocataireId == utilisateurId.Value) &&
                !p.Contrat.EstSupprime &&
                !p.Contrat.UniteLocative.EstSupprime &&
                !p.Contrat.UniteLocative.BienImmobilier.EstSupprime,
                cancellationToken);

        if (paiement == null)
        {
            return NotFound(new
            {
                Message = "Paiement introuvable ou inaccessible."
            });
        }

        var contrat = paiement.Contrat;

        if (contrat.Statut != StatutContrat.Actif)
        {
            return BadRequest(new
            {
                Message = "Le contrat associé à ce paiement n'est plus actif."
            });
        }

        if (string.IsNullOrWhiteSpace(contrat.Locataire?.Email))
        {
            return BadRequest(new
            {
                Message = "Le locataire doit disposer d'une adresse email valide."
            });
        }

        // 4. Vérifier que le paiement n'est pas déjà confirmé.
        if (paiement.StatutTransaction == StatutTransaction.Confirme ||
            paiement.Tentatives.Any(t =>
                !t.EstSupprime &&
                t.Statut == StatutTransaction.Confirme))
        {
            return Conflict(new
            {
                Message = "Ce paiement est déjà confirmé. Aucun nouvel essai n'est autorisé."
            });
        }

        // 5. Récupérer les tentatives existantes.
        var tentatives = paiement.Tentatives
            .Where(t => !t.EstSupprime)
            .OrderByDescending(t => t.DateInitiation)
            .ToList();

        var tentativesEnAttente = tentatives
            .Where(t => t.Statut == StatutTransaction.EnAttente)
            .ToList();

        if (tentativesEnAttente.Count > 1)
        {
            return Conflict(new
            {
                Message = "Plusieurs tentatives sont encore en attente. Une vérification manuelle est nécessaire."
            });
        }

        var derniereTentative = tentatives.FirstOrDefault();

        // 6. Vérifier auprès de Fapshi toute tentative encore en attente.
        if (tentativesEnAttente.Count == 1)
        {
            var tentativeEnAttente = tentativesEnAttente[0];

            if (string.IsNullOrWhiteSpace(
                    tentativeEnAttente.TransIdFapshi))
            {
                return Conflict(new
                {
                    Message = "La précédente tentative n'a pas encore de référence Fapshi exploitable. Vérification nécessaire avant de réessayer."
                });
            }

            VerificationPaiementResult verification;

            try
            {
                verification = await paiementProvider.VerifierAsync(
                    tentativeEnAttente.TransIdFapshi,
                    cancellationToken);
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
                    "Erreur lors de la vérification de la tentative {TentativeId}.",
                    tentativeEnAttente.Id);

                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    Message = "Impossible de vérifier la précédente tentative auprès de Fapshi. Veuillez réessayer ultérieurement."
                });
            }

            if (!verification.Succes ||
                string.IsNullOrWhiteSpace(verification.Statut))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    Message = verification.MessageErreur ??
                        "La vérification de la précédente tentative a échoué. Aucun nouvel essai ne peut être lancé pour le moment."
                });
            }

            var statutFapshi = verification.Statut.Trim().ToUpperInvariant();

            if (statutFapshi == "SUCCESSFUL")
            {
                var resultatConfirmation =
                    await ConfirmerPaiementFapshiAsync(
                        paiement.Id,
                        tentativeEnAttente.Id,
                        verification,
                        cancellationToken);

                return resultatConfirmation switch
                {
                    ResultatConfirmationFapshi.Confirme =>
                        Ok(new
                        {
                            Message = "Le paiement a été confirmé avec succès.",
                            PaiementId = paiement.Id,
                            Statut = StatutTransaction.Confirme.ToString()
                        }),

                    ResultatConfirmationFapshi.DejaTraite =>
                        Conflict(new
                        {
                            Message = "Ce paiement est déjà confirmé."
                        }),

                    ResultatConfirmationFapshi.Anomalie =>
                        Conflict(new
                        {
                            Message = "Fapshi confirme le paiement, mais une anomalie financière a été détectée. Le paiement est conservé en attente de vérification."
                        }),

                    _ => Conflict(new
                    {
                        Message = "La confirmation n'a pas pu être finalisée. Une vérification est nécessaire."
                    })
                };
            }

            if (statutFapshi != "FAILED" &&
                statutFapshi != "EXPIRED")
            {
                return Conflict(new
                {
                    Message = "La précédente transaction est toujours en cours ou son statut n'est pas définitif. Veuillez patienter avant de réessayer.",
                    StatutFapshi = verification.Statut
                });
            }

            // La tentative précédente est réellement échouée ou expirée.
            tentativeEnAttente.Statut = StatutTransaction.Echoue;
            tentativeEnAttente.MotifEchec =
                $"Transaction Fapshi : {statutFapshi}.";

            paiement.StatutTransaction = StatutTransaction.Echoue;
            paiement.MotifEchec = tentativeEnAttente.MotifEchec;

            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (derniereTentative == null &&
                 paiement.StatutTransaction == StatutTransaction.EnAttente &&
                 !string.IsNullOrWhiteSpace(
                     paiement.ReferenceTransactionOperateur))
        {
            // Compatibilité avec les anciens paiements sans TentativePaiement.
            var verification = await paiementProvider.VerifierAsync(
                paiement.ReferenceTransactionOperateur,
                cancellationToken);

            if (!verification.Succes ||
                string.IsNullOrWhiteSpace(verification.Statut))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    Message = "Impossible de vérifier l'ancienne transaction auprès de Fapshi."
                });
            }

            var statutFapshi = verification.Statut.Trim().ToUpperInvariant();

            if (statutFapshi == "SUCCESSFUL")
            {
                var resultatConfirmation =
                    await ConfirmerPaiementFapshiAsync(
                        paiement.Id,
                        null,
                        verification,
                        cancellationToken);

                return resultatConfirmation switch
                {
                    ResultatConfirmationFapshi.Confirme =>
                        Ok(new
                        {
                            Message = "L'ancien paiement a été confirmé avec succès.",
                            PaiementId = paiement.Id,
                            Statut = StatutTransaction.Confirme.ToString()
                        }),

                    ResultatConfirmationFapshi.Anomalie =>
                        Conflict(new
                        {
                            Message = "Fapshi confirme l'ancien paiement, mais une anomalie financière nécessite une vérification."
                        }),

                    ResultatConfirmationFapshi.DejaTraite =>
                        Conflict(new
                        {
                            Message = "Ce paiement est déjà confirmé."
                        }),

                    _ => Conflict(new
                    {
                        Message = "La confirmation de l'ancien paiement nécessite une vérification."
                    })
                };
            }

            if (statutFapshi != "FAILED" &&
                statutFapshi != "EXPIRED")
            {
                return Conflict(new
                {
                    Message = "L'ancienne transaction n'a pas encore un statut définitif.",
                    StatutFapshi = verification.Statut
                });
            }

            paiement.StatutTransaction = StatutTransaction.Echoue;
            paiement.MotifEchec = $"Transaction Fapshi : {statutFapshi}.";

            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (derniereTentative != null &&
                 derniereTentative.Statut != StatutTransaction.Echoue)
        {
            return Conflict(new
            {
                Message = "La dernière tentative n'est pas dans un état permettant un nouvel essai."
            });
        }

        // 7. Vérifier les conditions financières actuelles.
        var erreurFinanciere = ValiderConditionsFinancieres(
            contrat,
            paiement.TypePaiement);

        if (erreurFinanciere != null)
        {
            return BadRequest(new
            {
                Message = erreurFinanciere
            });
        }

        var montantDu = CalculerMontantDu(
            contrat,
            paiement.TypePaiement,
            paiement.Montant);

        var montantDejaConfirme =
            await CalculerMontantDejaConfirmeAsync(
                contrat.Id,
                paiement.TypePaiement,
                paiement.MoisLoyer,
                cancellationToken);

        var montantRestant = paiement.TypePaiement == TypePaiement.Autre
            ? (decimal?)null
            : montantDu - montantDejaConfirme;

        if (montantRestant.HasValue &&
            montantRestant.Value <= 0)
        {
            return Conflict(new
            {
                Message = "Ce montant exigible est déjà intégralement réglé.",
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme
            });
        }

        if (montantRestant.HasValue &&
            paiement.Montant > montantRestant.Value)
        {
            return Conflict(new
            {
                Message = "Le solde restant est maintenant inférieur au montant de ce paiement. Une nouvelle opération doit être créée pour le montant restant.",
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = montantRestant.Value,
                MontantPaiementInitial = paiement.Montant
            });
        }

        // 8. Créer une nouvelle tentative sur le même paiement.
        var maintenant = DateTime.UtcNow;

        var nouvelleTentative = new TentativePaiement
        {
            Id = Guid.NewGuid(),
            PaiementId = paiement.Id,

            ReferenceExterne = Guid.NewGuid().ToString("N"),

            ModePaiement = request.ModePaiement,
            Telephone = request.Telephone.Trim(),

            Statut = StatutTransaction.EnAttente,
            DateInitiation = maintenant,
            DateCreation = maintenant,
            EstSupprime = false
        };

        _context.TentativesPaiement.Add(nouvelleTentative);

        paiement.StatutTransaction = StatutTransaction.EnAttente;
        paiement.MotifEchec = null;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // SQL Server : 2601 = index unique,
            // 2627 = contrainte de clé unique.
            if (ex.GetBaseException() is SqlException sqlException &&
                (sqlException.Number == 2601 ||
                 sqlException.Number == 2627))
            {
                _logger.LogWarning(
                    ex,
                    "Une tentative active existe déjà pour le paiement {PaiementId}.",
                    paiement.Id);

                return Conflict(new
                {
                    Message = "Une autre tentative de paiement vient d'être lancée. Veuillez actualiser la page avant de réessayer."
                });
            }

            throw;
        }

        // 9. Génération du jeton et de la description.
        var jetonRetour = GenererJetonRetour(paiement.Id);

        var description = ConstruireDescriptionPaiement(
            paiement.TypePaiement,
            paiement.MoisLoyer,
            paiement.NumeroQuittance);

        try
        {
            // 10. Initialisation de la nouvelle tentative auprès de Fapshi.
            var resultat = await paiementProvider.InitierAsync(
                new InitierPaiementContext(
                    PaiementId: paiement.Id,
                    ReferenceExterne: nouvelleTentative.ReferenceExterne,
                    Montant: paiement.Montant,
                    Telephone: nouvelleTentative.Telephone,
                    EmailClient: contrat.Locataire.Email.Trim(),
                    NomClient: (
                        contrat.Locataire.Nom + " " +
                        contrat.Locataire.Prenom).Trim(),
                    ModePaiement: nouvelleTentative.ModePaiement,
                    Description: description,
                    JetonRetour: jetonRetour
                ),
                cancellationToken);

            // 11. Gestion d'un échec d'initialisation.
            if (!resultat.Succes)
            {
                nouvelleTentative.TransIdFapshi =
                    resultat.TransIdFapshi;

                if (string.IsNullOrWhiteSpace(
                        resultat.TransIdFapshi))
                {
                    nouvelleTentative.Statut =
                        StatutTransaction.Echoue;

                    nouvelleTentative.MotifEchec =
                        resultat.MessageErreur;

                    paiement.StatutTransaction =
                        StatutTransaction.Echoue;

                    paiement.MotifEchec =
                        resultat.MessageErreur;
                }

                await _context.SaveChangesAsync(cancellationToken);

                return BadRequest(new
                {
                    Message = resultat.MessageErreur ??
                        "Impossible d'initialiser la nouvelle tentative."
                });
            }

            // 12. Enregistrement de la référence Fapshi.
            nouvelleTentative.TransIdFapshi =
                resultat.TransIdFapshi;

            // Compatibilité avec les anciennes fonctionnalités.
            paiement.ReferenceTransactionOperateur =
                resultat.TransIdFapshi;

            paiement.ModePaiement = request.ModePaiement;

            await _context.SaveChangesAsync(cancellationToken);

            // 13. Réponse à Angular.
            var tentativeId = nouvelleTentative.Id;
            var referenceExterne = nouvelleTentative.ReferenceExterne;
            var transIdFapshi = nouvelleTentative.TransIdFapshi;

            return Ok(new
            {
                Message = "Nouvelle tentative initialisée. Redirection vers Fapshi.",

                PaiementId = paiement.Id,
                TentativeId = tentativeId,

                paiement.TypePaiement,
                paiement.NumeroQuittance,
                paiement.MoisLoyer,
                paiement.Montant,
                paiement.MontantDu,

                MontantDejaConfirme = montantDejaConfirme,

                MontantRestant = montantRestant.HasValue
                    ? montantRestant.Value - paiement.Montant
                    : (decimal?)null,

                ModePaiement = nouvelleTentative.ModePaiement,
                Telephone = nouvelleTentative.Telephone,

                ReferenceExterne = referenceExterne,
                TransIdFapshi = transIdFapshi,

                UrlPaiement = resultat.UrlPaiement,

                Statut = paiement.StatutTransaction.ToString()
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Ne pas déclarer la tentative échouée :
            // Fapshi a éventuellement pu la créer.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Résultat incertain lors de la reprise Fapshi. Paiement : {PaiementId}, tentative : {TentativeId}.",
                paiement.Id,
                nouvelleTentative.Id);

            nouvelleTentative.MotifEchec =
                "Résultat de l'initialisation incertain. Vérification Fapshi nécessaire.";

            await _context.SaveChangesAsync(CancellationToken.None);

            throw;
        }
    }

    // ============================================================
    // 10. GÉNÉRER UN JETON DE RETOUR
    // ============================================================
    private string GenererJetonRetour(Guid paiementId)
    {
        return _retourProtector.Protect(
            paiementId.ToString("D"),
            DureeValiditeJetonRetour);
    }

    // ============================================================
    // 11. VALIDER UN JETON DE RETOUR
    // ============================================================

    private bool ValiderJetonRetour(
        Guid paiementId,
        string? jeton)
    {
        if (paiementId == Guid.Empty ||
            string.IsNullOrWhiteSpace(jeton))
        {
            return false;
        }

        try
        {
            var contenu = _retourProtector.Unprotect(
                jeton,
                out DateTimeOffset expiration);

            return expiration > DateTimeOffset.UtcNow &&
                   Guid.TryParse(contenu, out var paiementIdDuJeton) &&
                   paiementIdDuJeton == paiementId;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    // ============================================================
    // 12. MARQUER UN PAIEMENT COMME ÉCHOUÉ
    // ============================================================


    private async Task MarquerTentativeEchoueeAsync(
        Guid tentativeId,
        string motif,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var tentative = await _context.TentativesPaiement
            .FirstOrDefaultAsync(
                t => t.Id == tentativeId &&
                     !t.EstSupprime &&
                     t.Statut == StatutTransaction.EnAttente,
                cancellationToken);

        if (tentative == null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        tentative.Statut = StatutTransaction.Echoue;
        tentative.MotifEchec = motif;

        var autreTentativeEnAttente =
            await _context.TentativesPaiement.AnyAsync(
                t => t.PaiementId == tentative.PaiementId &&
                     t.Id != tentative.Id &&
                     !t.EstSupprime &&
                     t.Statut == StatutTransaction.EnAttente,
                cancellationToken);

        if (!autreTentativeEnAttente)
        {
            var paiement = await _context.Paiements
                .FirstOrDefaultAsync(
                    p => p.Id == tentative.PaiementId &&
                         !p.EstSupprime &&
                         p.StatutTransaction == StatutTransaction.EnAttente,
                    cancellationToken);

            if (paiement != null)
            {
                paiement.StatutTransaction = StatutTransaction.Echoue;
                paiement.MotifEchec = motif;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }


    private async Task MarquerPaiementEchoueAsync(
        Guid paiementId,
        string motif,
        CancellationToken cancellationToken)
    {
        await _context.Paiements
            .Where(p =>
                p.Id == paiementId &&
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.EnAttente)
            .ExecuteUpdateAsync(update => update
                .SetProperty(
                    p => p.StatutTransaction,
                    StatutTransaction.Echoue)
                .SetProperty(
                    p => p.MotifEchec,
                    motif),
                cancellationToken);
    }

    // ============================================================
    // 13. VÉRIFIER L'ACCÈS À UN CONTRAT
    // ============================================================

    private async Task<bool> EstContratAccessibleAsync(
        Guid contratId,
        CancellationToken cancellationToken)
    {
        var query = _context.Contrats
            .AsNoTracking()
            .Where(c =>
                c.Id == contratId &&
                !c.EstSupprime &&
                !c.UniteLocative.EstSupprime &&
                !c.UniteLocative.BienImmobilier.EstSupprime);

        if (User.IsInRole(nameof(RoleUtilisateur.Locataire)))
        {
            var utilisateurId = GetCurrentUserId();

            if (utilisateurId == null)
            {
                return false;
            }

            query = query.Where(c =>
                c.LocataireId == utilisateurId.Value);
        }
        else
        {
            var societeId = await GetSocieteIdUtilisateurConnecteAsync(
                cancellationToken);

            if (societeId == null)
            {
                return false;
            }

            query = query.Where(c =>
                c.UniteLocative.BienImmobilier.SocieteId ==
                societeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    // ============================================================
    // 14. RÉCUPÉRER UN PAIEMENT ACCESSIBLE
    // ============================================================

    private async Task<Paiement?> GetPaiementAccessibleAsync(
        Guid paiementId,
        CancellationToken cancellationToken,
        bool inclureRelations = false)
    {
        if (paiementId == Guid.Empty)
        {
            return null;
        }

        IQueryable<Paiement> query = _context.Paiements;

        if (inclureRelations)
        {
            query = query
                .Include(p => p.Contrat)
                    .ThenInclude(c => c.Locataire)
                .Include(p => p.Contrat)
                    .ThenInclude(c => c.UniteLocative)
                        .ThenInclude(u => u.BienImmobilier);
        }

        query = query.Where(p =>
            p.Id == paiementId &&
            !p.EstSupprime &&
            !p.Contrat.EstSupprime &&
            !p.Contrat.UniteLocative.EstSupprime &&
            !p.Contrat.UniteLocative.BienImmobilier.EstSupprime);

        if (User.IsInRole(nameof(RoleUtilisateur.Locataire)))
        {
            var utilisateurId = GetCurrentUserId();

            if (utilisateurId == null)
            {
                return null;
            }

            query = query.Where(p =>
                p.Contrat.LocataireId == utilisateurId.Value);
        }
        else
        {
            var societeId = await GetSocieteIdUtilisateurConnecteAsync(
                cancellationToken);

            if (societeId == null)
            {
                return null;
            }

            query = query.Where(p =>
                p.Contrat.UniteLocative.BienImmobilier.SocieteId ==
                societeId.Value);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    // ============================================================
    // 15. CALCULER LE MONTANT EXIGIBLE SELON LE TYPE
    // ============================================================

    private static decimal CalculerMontantDu(
        Contrat contrat,
        TypePaiement? typePaiement,
        decimal montantAutre)
    {
        return typePaiement switch
        {
            TypePaiement.Loyer =>
                contrat.MontantLoyer,

            TypePaiement.ChargesLocatives =>
                contrat.MontantChargesLocatives ?? 0m,

            TypePaiement.Caution =>
                contrat.MontantCaution,

            TypePaiement.Autre =>
                montantAutre,

            _ => 0m
        };
    }

    // ============================================================
    // 16. VÉRIFIER LES CONDITIONS FINANCIÈRES
    // ============================================================

    private static string? ValiderConditionsFinancieres(
        Contrat contrat,
        TypePaiement? typePaiement)
    {
        return typePaiement switch
        {
            TypePaiement.Loyer when contrat.MontantLoyer <= 0m =>
                "Le montant du loyer n'est pas correctement configuré dans ce contrat.",

            TypePaiement.ChargesLocatives
                when contrat.MontantChargesLocatives.GetValueOrDefault() <= 0m =>
                "Aucune charge locative mensuelle n'est prévue dans ce contrat.",

            TypePaiement.Caution when contrat.MontantCaution <= 0m =>
                "Le montant de la caution n'est pas configuré dans ce contrat.",

            TypePaiement.Autre => null,

            TypePaiement.Loyer or
            TypePaiement.ChargesLocatives or
            TypePaiement.Caution => null,

            _ => "Le type de paiement sélectionné est invalide."
        };
    }

    // ============================================================
    // 17. VÉRIFIER LA COHÉRENCE DU MOIS AVEC LE TYPE
    // ============================================================

    private static bool MoisEtTypeValides(
        Contrat contrat,
        TypePaiement typePaiement,
        DateTime? moisLoyer)
    {
        if (typePaiement == TypePaiement.Loyer ||
            typePaiement == TypePaiement.ChargesLocatives)
        {
            if (!moisLoyer.HasValue)
            {
                return false;
            }

            var moisNormalise =
                NormaliserMoisLoyer(moisLoyer.Value);

            return MoisDansPeriodeContrat(
                contrat,
                moisNormalise);
        }

        return moisLoyer == null;
    }

    // ============================================================
    // 18. CALCULER LE TOTAL DÉJÀ CONFIRMÉ
    // ============================================================

    private async Task<decimal> CalculerMontantDejaConfirmeAsync(
        Guid contratId,
        TypePaiement? typePaiement,
        DateTime? moisLoyer,
        CancellationToken cancellationToken,
        Guid? paiementExcluId = null)
    {
        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                p.ContratId == contratId &&
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.Confirme);

        if (paiementExcluId.HasValue)
        {
            query = query.Where(
                p => p.Id != paiementExcluId.Value);
        }

        if (typePaiement == null)
        {
            query = query.Where(p =>
                p.TypePaiement == null &&
                p.MoisLoyer == moisLoyer);
        }
        else if (
            typePaiement == TypePaiement.Loyer ||
            typePaiement == TypePaiement.ChargesLocatives)
        {
            if (!moisLoyer.HasValue)
            {
                return 0m;
            }

            var moisNormalise =
                NormaliserMoisLoyer(moisLoyer.Value);

            query = query.Where(p =>
                p.TypePaiement == typePaiement &&
                p.MoisLoyer == moisNormalise);
        }
        else
        {
            query = query.Where(p =>
                p.TypePaiement == typePaiement);
        }

        return await query.SumAsync(
            p => (decimal?)p.Montant,
            cancellationToken) ?? 0m;
    }


    // ============================================================
    // 19. VÉRIFIER L'EXISTENCE D'UN PAIEMENT EN ATTENTE
    // ============================================================


    private async Task<bool> ExistePaiementEnAttenteAsync(
        Guid contratId,
        TypePaiement typePaiement,
        DateTime? moisLoyer,
        CancellationToken cancellationToken)
    {
        var query = _context.Paiements
            .AsNoTracking()
            .Where(p =>
                p.ContratId == contratId &&
                p.TypePaiement == typePaiement &&
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.EnAttente);

        if (typePaiement == TypePaiement.Loyer ||
            typePaiement == TypePaiement.ChargesLocatives)
        {
            if (!moisLoyer.HasValue)
                return false;

            var moisNormalise = NormaliserMoisLoyer(moisLoyer.Value);

            query = query.Where(p => p.MoisLoyer == moisNormalise);
        }
        else if (typePaiement == TypePaiement.Caution)
        {
            // Une caution en attente bloque une seconde caution
            // pour le même contrat.
        }
        else if (typePaiement == TypePaiement.Autre)
        {
            // Chaque autre paiement est une opération indépendante.
            return false;
        }

        return await query.AnyAsync(cancellationToken);
    }


    // ============================================================
    // 20. CONSTRUIRE LA DESCRIPTION DU PAIEMENT
    // ============================================================

    private static string ConstruireDescriptionPaiement(
        TypePaiement? typePaiement,
        DateTime? moisLoyer,
        string numeroQuittance)
    {
        var libelle = typePaiement switch
        {
            TypePaiement.Loyer => "Loyer",
            TypePaiement.ChargesLocatives => "Charges locatives",
            TypePaiement.Caution => "Caution",
            TypePaiement.Autre => "Autre paiement",
            _ => "Paiement"
        };

        var periode = moisLoyer.HasValue
            ? $" {moisLoyer.Value:MM/yyyy}"
            : string.Empty;

        return $"{libelle}{periode} - {numeroQuittance}";
    }

    // ============================================================
    // 21. SOCIÉTÉ DE L'UTILISATEUR CONNECTÉ
    // ============================================================

    private async Task<Guid?> GetSocieteIdUtilisateurConnecteAsync(
        CancellationToken cancellationToken)
    {
        var utilisateurId = GetCurrentUserId();

        if (utilisateurId == null)
        {
            return null;
        }

        return await _context.Utilisateurs
            .AsNoTracking()
            .Where(u =>
                u.Id == utilisateurId.Value &&
                !u.EstSupprime &&
                u.Statut)
            .Select(u => (Guid?)u.SocieteId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // ============================================================
    // 22. UTILISATEUR CONNECTÉ
    // ============================================================

    private Guid? GetCurrentUserId()
    {
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue("Id");

        return Guid.TryParse(userId, out var parsedUserId)
            ? parsedUserId
            : null;
    }

    // ============================================================
    // 23. NORMALISER LE MOIS DE LOYER
    // ============================================================

    private static DateTime NormaliserMoisLoyer(
        DateTime moisLoyer)
    {
        return new DateTime(
            moisLoyer.Year,
            moisLoyer.Month,
            1);
    }


    private async Task<ResultatConfirmationFapshi> ConfirmerPaiementFapshiAsync(
        Guid paiementId,
        Guid? tentativeId,
        VerificationPaiementResult verification,
        CancellationToken cancellationToken)
    {
        // Une confirmation ne peut être traitée que si Fapshi
        // indique explicitement SUCCESSFUL.
        if (!verification.Succes ||
            !string.Equals(
                verification.Statut?.Trim(),
                "SUCCESSFUL",
                StringComparison.OrdinalIgnoreCase))
        {
            return ResultatConfirmationFapshi.TentativeNonValide;
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var paiement = await _context.Paiements
            .Include(p => p.Contrat)
                .ThenInclude(c => c.Locataire)
            .FirstOrDefaultAsync(
                p => p.Id == paiementId && !p.EstSupprime,
                cancellationToken);

        if (paiement == null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ResultatConfirmationFapshi.PaiementIntrouvable;
        }

        // Idempotence : un paiement déjà confirmé ne doit pas
        // être confirmé une seconde fois.
        if (paiement.StatutTransaction == StatutTransaction.Confirme)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ResultatConfirmationFapshi.DejaTraite;
        }

        if (paiement.StatutTransaction != StatutTransaction.EnAttente)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ResultatConfirmationFapshi.TentativeNonValide;
        }

        TentativePaiement? tentative = null;

        if (tentativeId.HasValue)
        {
            tentative = await _context.TentativesPaiement
                .FirstOrDefaultAsync(
                    t => t.Id == tentativeId.Value &&
                         t.PaiementId == paiementId &&
                         !t.EstSupprime,
                    cancellationToken);

            if (tentative == null ||
                tentative.Statut != StatutTransaction.EnAttente)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ResultatConfirmationFapshi.TentativeNonValide;
            }
        }

        // Vérification des informations financières retournées
        // par Fapshi.
        string? motifAnomalie = null;

        if (!verification.Montant.HasValue)
        {
            motifAnomalie =
                "ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL, mais le montant reçu est absent.";
        }
        else if (string.IsNullOrWhiteSpace(verification.Devise))
        {
            motifAnomalie =
                "ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL, mais la devise reçue est absente.";
        }
        else if (verification.Montant.Value != paiement.Montant)
        {
            motifAnomalie =
                $"ANOMALIE À VÉRIFIER : montant reçu ({verification.Montant.Value}) différent du montant attendu ({paiement.Montant}).";
        }
        else if (!string.Equals(
                     verification.Devise.Trim(),
                     "XAF",
                     StringComparison.OrdinalIgnoreCase))
        {
            motifAnomalie =
                $"ANOMALIE À VÉRIFIER : devise reçue inattendue ({verification.Devise}).";
        }

        if (motifAnomalie != null)
        {
            paiement.MotifEchec = motifAnomalie;

            if (tentative != null)
                tentative.MotifEchec = motifAnomalie;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogCritical(
                "Transaction Fapshi SUCCESSFUL avec anomalie financière. Paiement {PaiementId}, tentative {TentativeId}, montant attendu {MontantAttendu}, montant reçu {MontantRecu}, devise {Devise}.",
                paiementId,
                tentativeId,
                paiement.Montant,
                verification.Montant,
                verification.Devise);

            return ResultatConfirmationFapshi.Anomalie;
        }

        // Vérification du plafond exigible.
        // Une transaction réellement encaissée ne doit jamais être
        // déclarée échouée en cas de dépassement.
        if (paiement.TypePaiement.HasValue &&
            paiement.TypePaiement.Value != TypePaiement.Autre)
        {
            var dejaConfirme =
                await CalculerMontantDejaConfirmeAsync(
                    paiement.ContratId,
                    paiement.TypePaiement.Value,
                    paiement.MoisLoyer,
                    cancellationToken,
                    paiement.Id);

            if (dejaConfirme + paiement.Montant > paiement.MontantDu)
            {
                const string motif =
                    "ANOMALIE À VÉRIFIER : Fapshi indique SUCCESSFUL, mais le paiement dépasse le montant exigible restant.";

                paiement.MotifEchec = motif;

                if (tentative != null)
                    tentative.MotifEchec = motif;

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogCritical(
                    "Paiement Fapshi réussi dépassant le montant exigible. Paiement {PaiementId}, tentative {TentativeId}, montant {Montant}, montant déjà confirmé {MontantDejaConfirme}, montant dû {MontantDu}.",
                    paiementId,
                    tentativeId,
                    paiement.Montant,
                    dejaConfirme,
                    paiement.MontantDu);

                return ResultatConfirmationFapshi.Anomalie;
            }
        }

        // Confirmation de la tentative.
        var maintenant = DateTime.UtcNow;

        if (tentative != null)
        {
            tentative.Statut = StatutTransaction.Confirme;
            tentative.DateConfirmation = maintenant;
            tentative.MotifEchec = null;
        }

        // Confirmation du paiement.
        paiement.StatutTransaction = StatutTransaction.Confirme;
        paiement.DateConfirmation = maintenant;
        paiement.DatePaiement = maintenant;
        paiement.MotifEchec = null;

        // Les montants encaissés ne sont renseignés qu'après
        // confirmation effective de la transaction.
        paiement.MontantLoyerEncaisse =
            paiement.TypePaiement == TypePaiement.Loyer
                ? paiement.Montant
                : 0m;

        paiement.MontantChargesLocativesEncaisse =
            paiement.TypePaiement == TypePaiement.ChargesLocatives
                ? paiement.Montant
                : 0m;

        // Création de la notification sans doublon.
        var notificationExiste =
            await _context.NotificationsEmails
                .IgnoreQueryFilters()
                .AnyAsync(
                    n => n.PaiementId == paiement.Id,
                    cancellationToken);

        if (!notificationExiste)
        {
            var locataire = paiement.Contrat.Locataire;

            if (!string.IsNullOrWhiteSpace(locataire?.Email))
            {
                _context.NotificationsEmails.Add(
                    new NotificationEmail
                    {
                        Id = Guid.NewGuid(),
                        PaiementId = paiement.Id,
                        EmailDestinataire = locataire.Email.Trim(),
                        NomDestinataire =
                            $"{locataire.Nom} {locataire.Prenom}".Trim(),
                        Sujet =
                            $"Confirmation de paiement MarionGI - {paiement.NumeroQuittance}",
                        Statut = StatutNotificationEmail.EnAttente,
                        NombreTentatives = 0,
                        DateProchaineTentative = maintenant,
                        DateCreation = maintenant,
                        EstSupprime = false
                    });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Paiement Fapshi confirmé dans MarionGI. Paiement {PaiementId}, tentative {TentativeId}.",
            paiementId,
            tentativeId);

        return ResultatConfirmationFapshi.Confirme;
    }


    private enum ResultatConfirmationFapshi
    {
        Confirme,
        DejaTraite,
        Anomalie,
        PaiementIntrouvable,
        TentativeNonValide
    }

    private static bool MoisDansPeriodeContrat(
        Contrat contrat,
        DateTime moisLoyer)
    {
        var debutMois = NormaliserMoisLoyer(moisLoyer);
        var finMois = debutMois.AddMonths(1).AddTicks(-1);

        return debutMois <= contrat.DateFin &&
               finMois >= contrat.DateDebut;
    }

    // ============================================================
    // 24. NUMÉRO DE QUITTANCE
    // ============================================================

    private static string GenererNumeroQuittance()
    {
        return
            $"Q-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    }
}

// =================================================================
// DTO : LISTE DES PAIEMENTS
// =================================================================

public sealed class PaiementListItemDto
{
    public Guid Id { get; set; }
    public Guid ContratId { get; set; }

    public DateTime DatePaiement { get; set; }
    public DateTime? DateConfirmation { get; set; }

    public TypePaiement? TypePaiement { get; set; }
    public DateTime? MoisLoyer { get; set; }

    public decimal Montant { get; set; }
    public decimal? MontantLoyerEncaisse { get; set; }
    public decimal? MontantChargesLocativesEncaisse { get; set; }
    public decimal MontantDu { get; set; }

    public ModePaiement Mode { get; set; }
    public StatutTransaction Statut { get; set; }

    public string NumeroQuittance { get; set; } = string.Empty;
    public string? ReferenceTransactionOperateur { get; set; }
    public decimal? FraisTransaction { get; set; }
    public string? MotifEchec { get; set; }

    public string LocataireNom { get; set; } = "N/A";
    public string UniteReference { get; set; } = "N/A";
    public string BienReference { get; set; } = "N/A";
    public string BienNom { get; set; } = "N/A";
}

// =================================================================
// DTO : PAIEMENT MOBILE MONEY
// =================================================================

public record InitierPaiementRequest(
    Guid ContratId,
    decimal Montant,
    TypePaiement TypePaiement,
    ModePaiement ModePaiement,
    string Telephone,
    DateTime? MoisLoyer);

// =================================================================
// DTO : PAIEMENT ESPÈCES
// =================================================================

public record PaiementEspecesRequest(
    Guid ContratId,
    decimal Montant,
    TypePaiement TypePaiement,
    DateTime? MoisLoyer);
