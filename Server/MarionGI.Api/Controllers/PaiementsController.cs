using System.Data;
using System.IO.Compression;
using System.Security.Claims;
using System.Security.Cryptography;
using MarionGI.Api.PaiementProvider;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Infrastructure.Pdf;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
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

    private static readonly TimeSpan DureeValiditeJetonRetour =
        TimeSpan.FromMinutes(30);

    public PaiementsController(
        MarionDbContext context,
        IQuittancePdfService pdfService,
        IConfiguration configuration,
        IDataProtectionProvider dataProtectionProvider, IWebHostEnvironment environment)
    {
        _context = context;
        _pdfService = pdfService;
        _configuration = configuration;

        _retourProtector = dataProtectionProvider
            .CreateProtector("MarionGI.Paiements.Confirmation.v1")
            .ToTimeLimitedDataProtector();
        _environment = environment;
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
            return BadRequest(new
            {
                Message = "Le type de paiement est invalide."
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

        if (string.IsNullOrWhiteSpace(contrat.Locataire?.Email))
        {
            return BadRequest(new
            {
                Message = "Le locataire doit disposer d'une adresse email valide pour recevoir sa confirmation de paiement."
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
            montantRestant.Value <= 0)
        {
            return Conflict(new
            {
                Message = "Le montant exigible pour ce type de paiement est déjà intégralement réglé.",
                TypePaiement = request.TypePaiement,
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme
            });
        }

        if (montantRestant.HasValue &&
            request.Montant > montantRestant.Value)
        {
            return BadRequest(new
            {
                Message = "Le versement dépasse le solde exigible.",
                TypePaiement = request.TypePaiement,
                MontantDu = montantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = montantRestant.Value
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

            MontantLoyerEncaisse =
                request.TypePaiement == TypePaiement.Loyer
                    ? request.Montant
                    : 0m,

            MontantChargesLocativesEncaisse =
                request.TypePaiement == TypePaiement.ChargesLocatives
                    ? request.Montant
                    : 0m,

            DatePaiement = maintenant,
            StatutTransaction = StatutTransaction.EnAttente,
            NumeroQuittance = GenererNumeroQuittance(),
            EnregistreParUtilisateurId = utilisateurId.Value,
            DateCreation = maintenant,
            EstSupprime = false
        };

        _context.Paiements.Add(paiement);

        await _context.SaveChangesAsync(cancellationToken);

        // Générer le jeton lié à ce paiement.
        var jetonRetour = GenererJetonRetour(paiement.Id);

        try
        {
            var description = ConstruireDescriptionPaiement(
                request.TypePaiement,
                moisLoyer,
                paiement.NumeroQuittance);

            var resultat = await paiementProvider.InitierAsync(
                new InitierPaiementContext(
                    PaiementId: paiement.Id,
                    Montant: paiement.Montant,
                    Telephone: request.Telephone.Trim(),
                    EmailClient: contrat.Locataire.Email.Trim(),
                    NomClient: (
                        contrat.Locataire.Nom + " " +
                        contrat.Locataire.Prenom).Trim(),
                    ModePaiement: paiement.ModePaiement,
                    Description: description,
                    JetonRetour: jetonRetour
                ),
                cancellationToken);

            if (!resultat.Succes)
            {
                paiement.StatutTransaction = StatutTransaction.Echoue;
                paiement.MotifEchec = resultat.MessageErreur;

                await _context.SaveChangesAsync(cancellationToken);

                return BadRequest(new
                {
                    Message = resultat.MessageErreur
                        ?? "Impossible d'initialiser le paiement."
                });
            }

            paiement.ReferenceTransactionOperateur =
                resultat.ReferenceExterne;

            await _context.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                Message = "Paiement initialisé. Redirection vers la page sécurisée Fapshi.",
                paiement.Id,
                paiement.TypePaiement,
                paiement.NumeroQuittance,
                paiement.MoisLoyer,
                paiement.Montant,
                paiement.MontantLoyerEncaisse,
                paiement.MontantChargesLocativesEncaisse,
                paiement.MontantDu,
                MontantDejaConfirme = montantDejaConfirme,
                MontantRestant = montantRestant.HasValue
                    ? montantRestant.Value - paiement.Montant
                    : (decimal?)null,
                paiement.ReferenceTransactionOperateur,
                UrlPaiement = resultat.UrlPaiement,
                Statut = paiement.StatutTransaction.ToString()
            });
        }
        catch
        {
            paiement.StatutTransaction = StatutTransaction.Echoue;
            paiement.MotifEchec =
                "Erreur lors de l'initialisation auprès du fournisseur.";

            await _context.SaveChangesAsync(cancellationToken);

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

        var montantConfirme =
            await CalculerMontantDejaConfirmeAsync(
                paiement.ContratId,
                paiement.TypePaiement,
                paiement.MoisLoyer,
                cancellationToken);

        decimal? montantRestant =
            paiement.TypePaiement == TypePaiement.Autre
                ? null
                : Math.Max(0m, paiement.MontantDu - montantConfirme);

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
        // Valider le jeton avant toute consultation du paiement.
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

        // Idempotence : ne pas retraiter une transaction finalisée.
        if (paiement.StatutTransaction != StatutTransaction.EnAttente)
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        var reference = paiement.ReferenceTransactionOperateur;

        if (string.IsNullOrWhiteSpace(reference))
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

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
            // Une indisponibilité temporaire de Fapshi
            // ne doit pas transformer le paiement en échec.
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        if (!verification.Succes)
        {
            return RedirigerVersConfirmation(paiementId, jeton!);
        }

        var statut = verification.Statut?
            .Trim()
            .ToUpperInvariant();

        if (statut == "SUCCESSFUL")
        {
            if (!verification.Montant.HasValue ||
                string.IsNullOrWhiteSpace(verification.Devise))
            {
                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            if (verification.Montant.Value != paiement.Montant)
            {
                await MarquerPaiementEchoueAsync(
                    paiementId,
                    "Le montant vérifié auprès de Fapshi ne correspond pas au montant attendu.",
                    cancellationToken);

                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            if (!string.Equals(
                    verification.Devise.Trim(),
                    "XAF",
                    StringComparison.OrdinalIgnoreCase))
            {
                await MarquerPaiementEchoueAsync(
                    paiementId,
                    $"Devise incorrecte reçue de Fapshi : {verification.Devise}.",
                    cancellationToken);

                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            // Confirmation du paiement et création de la notification
            // dans une seule transaction SQL.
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
                paiementAConfirmer.StatutTransaction !=
                    StatutTransaction.EnAttente)
            {
                await transaction.RollbackAsync(cancellationToken);

                return RedirigerVersConfirmation(paiementId, jeton!);
            }

            // Vérification du montant exigible.
            if (paiementAConfirmer.TypePaiement == null)
            {
                var dejaConfirme = await _context.Paiements
                    .Where(p =>
                        p.ContratId == paiementAConfirmer.ContratId &&
                        p.TypePaiement == null &&
                        p.MoisLoyer == paiementAConfirmer.MoisLoyer &&
                        p.Id != paiementAConfirmer.Id &&
                        !p.EstSupprime &&
                        p.StatutTransaction == StatutTransaction.Confirme)
                    .SumAsync(
                        p => (decimal?)p.Montant,
                        cancellationToken) ?? 0m;

                if (dejaConfirme + paiementAConfirmer.Montant >
                    paiementAConfirmer.MontantDu)
                {
                    paiementAConfirmer.StatutTransaction =
                        StatutTransaction.Echoue;

                    paiementAConfirmer.MotifEchec =
                        "La confirmation dépasserait le montant exigible de l'ancienne échéance.";

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    return RedirigerVersConfirmation(paiementId, jeton!);
                }
            }
            else if (paiementAConfirmer.TypePaiement != TypePaiement.Autre)
            {
                var dejaConfirme =
                    await CalculerMontantDejaConfirmeAsync(
                        paiementAConfirmer.ContratId,
                        paiementAConfirmer.TypePaiement.Value,
                        paiementAConfirmer.MoisLoyer,
                        cancellationToken,
                        paiementAConfirmer.Id);

                if (dejaConfirme + paiementAConfirmer.Montant >
                    paiementAConfirmer.MontantDu)
                {
                    paiementAConfirmer.StatutTransaction =
                        StatutTransaction.Echoue;

                    paiementAConfirmer.MotifEchec =
                        "La confirmation dépasserait le montant exigible pour ce type de paiement.";

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    return RedirigerVersConfirmation(paiementId, jeton!);
                }
            }

            // Confirmation définitive.
            var maintenant = DateTime.UtcNow;

            paiementAConfirmer.StatutTransaction =
                StatutTransaction.Confirme;

            paiementAConfirmer.DateConfirmation = maintenant;
            paiementAConfirmer.DatePaiement = maintenant;
            paiementAConfirmer.MotifEchec = null;

            // Éviter plusieurs notifications pour le même paiement.
            var notificationExiste =
                await _context.NotificationsEmails
                    .IgnoreQueryFilters()
                    .AnyAsync(
                        n => n.PaiementId == paiementAConfirmer.Id,
                        cancellationToken);

            if (!notificationExiste)
            {
                var locataire = paiementAConfirmer.Contrat.Locataire;

                if (!string.IsNullOrWhiteSpace(locataire?.Email))
                {
                    var notification = new NotificationEmail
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
                    };

                    _context.NotificationsEmails.Add(notification);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else if (statut == "FAILED" || statut == "EXPIRED")
        {
            var motif = statut == "FAILED"
                ? "Fapshi a confirmé l'échec de la transaction."
                : "La transaction Fapshi a expiré.";

            await MarquerPaiementEchoueAsync(
                paiementId,
                motif,
                cancellationToken);
        }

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

        var montantDejaConfirme =
            await CalculerMontantDejaConfirmeAsync(
                paiement.ContratId,
                paiement.TypePaiement,
                paiement.MoisLoyer,
                cancellationToken);

        var soldeRestant = Math.Max(
            0m,
            paiement.MontantDu - montantDejaConfirme);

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
        TypePaiement typePaiement,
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
        TypePaiement typePaiement)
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
            .Where(p =>
                p.ContratId == contratId &&
                p.TypePaiement == typePaiement &&
                !p.EstSupprime &&
                p.StatutTransaction == StatutTransaction.EnAttente);

        if (typePaiement == TypePaiement.Loyer)
        {
            if (!moisLoyer.HasValue)
            {
                return false;
            }

            var moisNormalise =
                NormaliserMoisLoyer(moisLoyer.Value);

            query = query.Where(
                p => p.MoisLoyer == moisNormalise);
        }

        return await query.AnyAsync(cancellationToken);
    }

    // ============================================================
    // 20. CONSTRUIRE LA DESCRIPTION DU PAIEMENT
    // ============================================================

    private static string ConstruireDescriptionPaiement(
        TypePaiement typePaiement,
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
