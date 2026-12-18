using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChargesBiensController : ControllerBase
{
    private readonly MarionDbContext _context;

    public ChargesBiensController(MarionDbContext context)
    {
        _context = context;
    }

    // ============================================================
    // GET : api/ChargesBiens
    // Liste des charges
    // ============================================================
    [HttpGet]
    [Authorize(Policy = "Charges.Read")]
    public async Task<IActionResult> GetCharges(
        [FromQuery] Guid? bienImmobilierId,
        [FromQuery] Guid? uniteLocativeId,
        [FromQuery] TypeCharge? typeCharge,
        [FromQuery] DateTime? dateDebut,
        [FromQuery] DateTime? dateFin,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        if (dateDebut.HasValue &&
            dateFin.HasValue &&
            dateDebut.Value.Date > dateFin.Value.Date)
        {
            return BadRequest(new
            {
                message = "La date de début doit précéder ou être égale à la date de fin."
            });
        }

        var query = _context.ChargesBiens
            .AsNoTracking()
            .Where(c =>
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value);

        if (bienImmobilierId.HasValue)
        {
            query = query.Where(c =>
                c.BienImmobilierId == bienImmobilierId.Value);
        }

        if (uniteLocativeId.HasValue)
        {
            query = query.Where(c =>
                c.UniteLocativeId == uniteLocativeId.Value);
        }

        if (typeCharge.HasValue)
        {
            if (!Enum.IsDefined(typeof(TypeCharge), typeCharge.Value))
            {
                return BadRequest(new
                {
                    message = "Le type de charge est invalide."
                });
            }

            query = query.Where(c =>
                c.TypeCharge == typeCharge.Value);
        }

        if (dateDebut.HasValue)
        {
            var debut = dateDebut.Value.Date;
            query = query.Where(c => c.DateDepense >= debut);
        }

        if (dateFin.HasValue)
        {
            var finExclusive = dateFin.Value.Date.AddDays(1);
            query = query.Where(c => c.DateDepense < finExclusive);
        }

        var charges = await query
            .OrderByDescending(c => c.DateDepense)
            .Select(c => new ChargeBienListeDto
            {
                Id = c.Id,

                BienImmobilierId = c.BienImmobilierId,
                NomBienImmobilier = c.BienImmobilier.Nom,

                UniteLocativeId = c.UniteLocativeId,
                ReferenceUnite = c.UniteLocative != null
                    ? c.UniteLocative.Reference
                    : null,

                DateDepense = c.DateDepense,
                DateFacture = c.DateFacture,

                TypeCharge = c.TypeCharge,
                Description = c.Description,

                NomFournisseur = c.NomFournisseur,
                NumeroContribuableFournisseur =
                    c.NumeroContribuableFournisseur,

                MontantTTC = c.MontantTTC,
                MontantHT = c.MontantHT,
                MontantTVA = c.MontantTVA,

                MontantTotalPaye = c.Paiements
                    .Where(p => !p.EstSupprime)
                    .Sum(p => (decimal?)p.MontantPaye) ?? 0m,

                SoldeRestant = c.MontantTTC -
                    (c.Paiements
                        .Where(p => !p.EstSupprime)
                        .Sum(p => (decimal?)p.MontantPaye) ?? 0m),

                Paiements = c.Paiements
                    .Where(p => !p.EstSupprime)
                    .OrderByDescending(p => p.DatePaiement)
                    .Select(p => new PaiementChargeBienDto
                    {
                        Id = p.Id,
                        MontantPaye = p.MontantPaye,
                        DatePaiement = p.DatePaiement,
                        ModePaiement = p.ModePaiement,
                        ReferencePaiement = p.ReferencePaiement,
                        CheminJustificatif = p.CheminJustificatif,
                        Observations = p.Observations,
                        DateCreation = p.DateCreation
                    })
                    .ToList(),

                ReferenceFacture = c.ReferenceFacture,
                CheminJustificatif = c.CheminJustificatif,

                StatutDeductibilite = c.StatutDeductibilite,
                MontantDeductibleFiscalement =
                    c.MontantDeductibleFiscalement,

                JustificationNonDeductibilite =
                    c.JustificationNonDeductibilite,

                DateValidationFiscale = c.DateValidationFiscale,
                Observations = c.Observations,

                DateCreation = c.DateCreation
            })
            .ToListAsync(cancellationToken);

        return Ok(charges);
    }

    // ============================================================
    // GET : api/ChargesBiens/{id}
    // Détail d'une charge et de ses paiements
    // ============================================================
    [HttpGet("{id:guid}")]
    [Authorize(Policy = "Charges.Read")]
    public async Task<IActionResult> GetCharge(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        var charge = await _context.ChargesBiens
            .AsNoTracking()
            .Where(c =>
                c.Id == id &&
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value)
            .Select(c => new ChargeBienListeDto
            {
                Id = c.Id,

                BienImmobilierId = c.BienImmobilierId,
                NomBienImmobilier = c.BienImmobilier.Nom,

                UniteLocativeId = c.UniteLocativeId,
                ReferenceUnite = c.UniteLocative != null
                    ? c.UniteLocative.Reference
                    : null,

                DateDepense = c.DateDepense,
                DateFacture = c.DateFacture,

                TypeCharge = c.TypeCharge,
                Description = c.Description,

                NomFournisseur = c.NomFournisseur,
                NumeroContribuableFournisseur =
                    c.NumeroContribuableFournisseur,

                MontantTTC = c.MontantTTC,
                MontantHT = c.MontantHT,
                MontantTVA = c.MontantTVA,

                MontantTotalPaye = c.Paiements
                    .Where(p => !p.EstSupprime)
                    .Sum(p => (decimal?)p.MontantPaye) ?? 0m,

                SoldeRestant = c.MontantTTC -
                    (c.Paiements
                        .Where(p => !p.EstSupprime)
                        .Sum(p => (decimal?)p.MontantPaye) ?? 0m),

                Paiements = c.Paiements
                    .Where(p => !p.EstSupprime)
                    .OrderByDescending(p => p.DatePaiement)
                    .Select(p => new PaiementChargeBienDto
                    {
                        Id = p.Id,
                        MontantPaye = p.MontantPaye,
                        DatePaiement = p.DatePaiement,
                        ModePaiement = p.ModePaiement,
                        ReferencePaiement = p.ReferencePaiement,
                        CheminJustificatif = p.CheminJustificatif,
                        Observations = p.Observations,
                        DateCreation = p.DateCreation
                    })
                    .ToList(),

                ReferenceFacture = c.ReferenceFacture,
                CheminJustificatif = c.CheminJustificatif,

                StatutDeductibilite = c.StatutDeductibilite,
                MontantDeductibleFiscalement =
                    c.MontantDeductibleFiscalement,

                JustificationNonDeductibilite =
                    c.JustificationNonDeductibilite,

                DateValidationFiscale = c.DateValidationFiscale,
                Observations = c.Observations,

                DateCreation = c.DateCreation
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (charge == null)
        {
            return NotFound(new
            {
                message = "Charge introuvable."
            });
        }

        return Ok(charge);
    }

    // ============================================================
    // POST : api/ChargesBiens
    // Création d'une charge
    // ============================================================
    [HttpPost]
    [Authorize(Policy = "Charges.Create")]
    public async Task<IActionResult> CreerCharge(
        [FromBody] CreerChargeBienRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        var erreur = ValiderCharge(
            request.DateDepense,
            request.TypeCharge,
            request.Description,
            request.MontantTTC,
            request.MontantHT,
            request.MontantTVA,
            request.ReferenceFacture,
            request.NomFournisseur,
            request.NumeroContribuableFournisseur,
            request.CheminJustificatif,
            request.Observations);

        if (erreur != null)
            return BadRequest(new { message = erreur });

        var bienExiste = await _context.BiensImmobiliers
            .AsNoTracking()
            .AnyAsync(b =>
                b.Id == request.BienImmobilierId &&
                b.SocieteId == societeId.Value &&
                !b.EstSupprime,
                cancellationToken);

        if (!bienExiste)
        {
            return BadRequest(new
            {
                message = "L'immeuble sélectionné est introuvable."
            });
        }

        if (request.UniteLocativeId.HasValue)
        {
            var uniteValide = await _context.UnitesLocatives
                .AsNoTracking()
                .AnyAsync(u =>
                    u.Id == request.UniteLocativeId.Value &&
                    u.BienImmobilierId == request.BienImmobilierId &&
                    !u.EstSupprime,
                    cancellationToken);

            if (!uniteValide)
            {
                return BadRequest(new
                {
                    message =
                        "L'unité locative sélectionnée n'appartient pas à cet immeuble ou n'existe pas."
                });
            }
        }

        var charge = new ChargeBien
        {
            Id = Guid.NewGuid(),

            BienImmobilierId = request.BienImmobilierId,
            UniteLocativeId = request.UniteLocativeId,

            DateDepense = request.DateDepense,
            DateFacture = request.DateFacture,

            TypeCharge = request.TypeCharge,
            Description = request.Description.Trim(),

            NomFournisseur = NettoyerTexte(request.NomFournisseur),
            NumeroContribuableFournisseur =
                NettoyerTexte(request.NumeroContribuableFournisseur),

            MontantTTC = request.MontantTTC,
            MontantHT = request.MontantHT,
            MontantTVA = request.MontantTVA,

            ReferenceFacture = NettoyerTexte(request.ReferenceFacture),
            CheminJustificatif = NettoyerTexte(request.CheminJustificatif),

            StatutDeductibilite = StatutDeductibilite.AQualifier,
            MontantDeductibleFiscalement = null,
            JustificationNonDeductibilite = null,
            DateValidationFiscale = null,

            Observations = NettoyerTexte(request.Observations),

            DateCreation = DateTime.UtcNow,
            EstSupprime = false
        };

        _context.ChargesBiens.Add(charge);

        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetCharge),
            new { id = charge.Id },
            new
            {
                message = "Charge enregistrée avec succès.",
                charge.Id,
                charge.BienImmobilierId,
                charge.UniteLocativeId,
                charge.DateDepense,
                charge.TypeCharge,
                charge.MontantTTC,
                MontantTotalPaye = 0m,
                SoldeRestant = charge.MontantTTC,
                charge.StatutDeductibilite
            });
    }

    // ============================================================
    // PUT : api/ChargesBiens/{id}
    // Modification d'une charge
    // ============================================================
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Charges.Update")]
    public async Task<IActionResult> ModifierCharge(
        Guid id,
        [FromBody] ModifierChargeBienRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        var erreur = ValiderCharge(
            request.DateDepense,
            request.TypeCharge,
            request.Description,
            request.MontantTTC,
            request.MontantHT,
            request.MontantTVA,
            request.ReferenceFacture,
            request.NomFournisseur,
            request.NumeroContribuableFournisseur,
            request.CheminJustificatif,
            request.Observations);

        if (erreur != null)
            return BadRequest(new { message = erreur });

        var charge = await _context.ChargesBiens
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value,
                cancellationToken);

        if (charge == null)
        {
            return NotFound(new
            {
                message = "Charge introuvable."
            });
        }

        var montantTotalPaye = await _context.PaiementsChargesBiens
            .AsNoTracking()
            .Where(p =>
                p.ChargeBienId == id &&
                !p.EstSupprime)
            .SumAsync(p => (decimal?)p.MontantPaye, cancellationToken) ?? 0m;

        if (request.MontantTTC < montantTotalPaye)
        {
            return BadRequest(new
            {
                message =
                    $"Le montant TTC ne peut pas être inférieur au montant déjà payé ({montantTotalPaye:N2})."
            });
        }

        var bienExiste = await _context.BiensImmobiliers
            .AsNoTracking()
            .AnyAsync(b =>
                b.Id == request.BienImmobilierId &&
                b.SocieteId == societeId.Value &&
                !b.EstSupprime,
                cancellationToken);

        if (!bienExiste)
        {
            return BadRequest(new
            {
                message = "L'immeuble sélectionné est introuvable."
            });
        }

        if (request.UniteLocativeId.HasValue)
        {
            var uniteValide = await _context.UnitesLocatives
                .AsNoTracking()
                .AnyAsync(u =>
                    u.Id == request.UniteLocativeId.Value &&
                    u.BienImmobilierId == request.BienImmobilierId &&
                    !u.EstSupprime,
                    cancellationToken);

            if (!uniteValide)
            {
                return BadRequest(new
                {
                    message =
                        "L'unité locative sélectionnée n'appartient pas à cet immeuble ou n'existe pas."
                });
            }
        }

        var qualificationARevoir =
            charge.BienImmobilierId != request.BienImmobilierId ||
            charge.UniteLocativeId != request.UniteLocativeId ||
            charge.DateDepense != request.DateDepense ||
            charge.DateFacture != request.DateFacture ||
            charge.TypeCharge != request.TypeCharge ||
            charge.Description != request.Description.Trim() ||
            charge.NomFournisseur != NettoyerTexte(request.NomFournisseur) ||
            charge.NumeroContribuableFournisseur !=
                NettoyerTexte(request.NumeroContribuableFournisseur) ||
            charge.MontantTTC != request.MontantTTC ||
            charge.MontantHT != request.MontantHT ||
            charge.MontantTVA != request.MontantTVA ||
            charge.ReferenceFacture != NettoyerTexte(request.ReferenceFacture) ||
            charge.CheminJustificatif != NettoyerTexte(request.CheminJustificatif);

        charge.BienImmobilierId = request.BienImmobilierId;
        charge.UniteLocativeId = request.UniteLocativeId;

        charge.DateDepense = request.DateDepense;
        charge.DateFacture = request.DateFacture;

        charge.TypeCharge = request.TypeCharge;
        charge.Description = request.Description.Trim();

        charge.NomFournisseur = NettoyerTexte(request.NomFournisseur);
        charge.NumeroContribuableFournisseur =
            NettoyerTexte(request.NumeroContribuableFournisseur);

        charge.MontantTTC = request.MontantTTC;
        charge.MontantHT = request.MontantHT;
        charge.MontantTVA = request.MontantTVA;

        charge.ReferenceFacture = NettoyerTexte(request.ReferenceFacture);
        charge.CheminJustificatif = NettoyerTexte(request.CheminJustificatif);

        charge.Observations = NettoyerTexte(request.Observations);

        if (qualificationARevoir)
        {
            charge.StatutDeductibilite =
                StatutDeductibilite.AQualifier;

            charge.MontantDeductibleFiscalement = null;
            charge.JustificationNonDeductibilite = null;
            charge.DateValidationFiscale = null;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = qualificationARevoir
                ? "Charge modifiée. Sa qualification fiscale doit être réexaminée."
                : "Charge modifiée avec succès.",

            charge.Id,
            charge.BienImmobilierId,
            charge.UniteLocativeId,
            charge.DateDepense,
            charge.TypeCharge,
            charge.MontantTTC,
            MontantTotalPaye = montantTotalPaye,
            SoldeRestant = charge.MontantTTC - montantTotalPaye,
            charge.StatutDeductibilite,
            charge.MontantDeductibleFiscalement
        });
    }

    // ============================================================
    // POST : api/ChargesBiens/{id}/paiements
    // Enregistrement d'un paiement réel
    // ============================================================
    [HttpPost("{id:guid}/paiements")]
    [Authorize(Policy = "Charges.Update")]
    public async Task<IActionResult> AjouterPaiement(
        Guid id,
        [FromBody] CreerPaiementChargeBienRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        var erreur = ValiderPaiement(request);

        if (erreur != null)
            return BadRequest(new { message = erreur });

        var charge = await _context.ChargesBiens
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value,
                cancellationToken);

        if (charge == null)
        {
            return NotFound(new
            {
                message = "Charge introuvable."
            });
        }

        var montantTotalPaye = await _context.PaiementsChargesBiens
            .AsNoTracking()
            .Where(p =>
                p.ChargeBienId == id &&
                !p.EstSupprime)
            .SumAsync(p => (decimal?)p.MontantPaye, cancellationToken) ?? 0m;

        var soldeRestant = charge.MontantTTC - montantTotalPaye;

        if (request.MontantPaye > soldeRestant)
        {
            return BadRequest(new
            {
                message =
                    $"Le paiement dépasse le solde restant. Solde disponible : {soldeRestant:N2}."
            });
        }

        var paiement = new PaiementChargeBien
        {
            Id = Guid.NewGuid(),

            ChargeBienId = charge.Id,

            MontantPaye = request.MontantPaye,
            DatePaiement = request.DatePaiement,
            ModePaiement = request.ModePaiement,

            ReferencePaiement = NettoyerTexte(request.ReferencePaiement),
            CheminJustificatif = NettoyerTexte(request.CheminJustificatif),
            Observations = NettoyerTexte(request.Observations),

            DateCreation = DateTime.UtcNow,
            EstSupprime = false
        };

        _context.PaiementsChargesBiens.Add(paiement);

        await _context.SaveChangesAsync(cancellationToken);

        var nouveauTotalPaye = montantTotalPaye + paiement.MontantPaye;
        var nouveauSolde = charge.MontantTTC - nouveauTotalPaye;

        return CreatedAtAction(
            nameof(GetCharge),
            new { id = charge.Id },
            new
            {
                message = "Paiement enregistré avec succès.",
                paiement.Id,
                paiement.ChargeBienId,
                paiement.MontantPaye,
                paiement.DatePaiement,
                paiement.ModePaiement,
                MontantTotalPaye = nouveauTotalPaye,
                SoldeRestant = nouveauSolde
            });
    }

    // ============================================================
    // PUT : api/ChargesBiens/{id}/qualification-fiscale
    // Qualification fiscale d'une charge
    // ============================================================
    [HttpPut("{id:guid}/qualification-fiscale")]
    [Authorize(Policy = "Charges.Update")]
    public async Task<IActionResult> QualifierCharge(
        Guid id,
        [FromBody] QualifierChargeBienRequest request,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        if (!Enum.IsDefined(
            typeof(StatutDeductibilite),
            request.StatutDeductibilite))
        {
            return BadRequest(new
            {
                message = "Le statut de déductibilité est invalide."
            });
        }

        var charge = await _context.ChargesBiens
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value,
                cancellationToken);

        if (charge == null)
        {
            return NotFound(new
            {
                message = "Charge introuvable."
            });
        }

        var justification = NettoyerTexte(
            request.JustificationNonDeductibilite);

        switch (request.StatutDeductibilite)
        {
            case StatutDeductibilite.AQualifier:

                if (request.MontantDeductibleFiscalement.HasValue)
                {
                    return BadRequest(new
                    {
                        message = "Une charge à qualifier ne peut pas avoir de montant déductible."
                    });
                }

                break;

            case StatutDeductibilite.NonDeductible:

                if (request.MontantDeductibleFiscalement.HasValue &&
                    request.MontantDeductibleFiscalement.Value != 0)
                {
                    return BadRequest(new
                    {
                        message = "Une charge non déductible doit avoir un montant déductible égal à zéro ou nul."
                    });
                }

                if (string.IsNullOrWhiteSpace(justification))
                {
                    return BadRequest(new
                    {
                        message = "La justification de la non-déductibilité est obligatoire."
                    });
                }

                break;

            case StatutDeductibilite.Deductible:

                if (!request.MontantDeductibleFiscalement.HasValue ||
                    request.MontantDeductibleFiscalement.Value <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Le montant déductible doit être supérieur à zéro."
                    });
                }

                if (request.MontantDeductibleFiscalement.Value >
                    charge.MontantTTC)
                {
                    return BadRequest(new
                    {
                        message = "Le montant déductible ne peut pas dépasser le montant TTC de la charge."
                    });
                }

                break;

            case StatutDeductibilite.PartiellementDeductible:

                if (!request.MontantDeductibleFiscalement.HasValue ||
                    request.MontantDeductibleFiscalement.Value <= 0)
                {
                    return BadRequest(new
                    {
                        message = "Le montant partiellement déductible doit être supérieur à zéro."
                    });
                }

                if (request.MontantDeductibleFiscalement.Value >=
                    charge.MontantTTC)
                {
                    return BadRequest(new
                    {
                        message = "Pour une déductibilité partielle, le montant déductible doit être inférieur au montant TTC."
                    });
                }

                break;
        }

        charge.StatutDeductibilite = request.StatutDeductibilite;

        charge.MontantDeductibleFiscalement =
            request.StatutDeductibilite == StatutDeductibilite.Deductible ||
            request.StatutDeductibilite == StatutDeductibilite.PartiellementDeductible
                ? request.MontantDeductibleFiscalement
                : null;

        charge.JustificationNonDeductibilite =
            request.StatutDeductibilite == StatutDeductibilite.NonDeductible
                ? justification
                : null;

        charge.DateValidationFiscale =
            request.StatutDeductibilite == StatutDeductibilite.AQualifier
                ? null
                : DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Qualification fiscale enregistrée avec succès.",
            charge.Id,
            charge.StatutDeductibilite,
            charge.MontantDeductibleFiscalement,
            charge.JustificationNonDeductibilite,
            charge.DateValidationFiscale
        });
    }

    // ============================================================
    // DELETE : api/ChargesBiens/{id}
    // Suppression logique
    // ============================================================
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Charges.Delete")]
    public async Task<IActionResult> SupprimerCharge(
        Guid id,
        CancellationToken cancellationToken)
    {
        var societeId = GetSocieteId();

        if (societeId == null)
            return Unauthorized(new { message = "Société introuvable." });

        var charge = await _context.ChargesBiens
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                !c.EstSupprime &&
                !c.BienImmobilier.EstSupprime &&
                c.BienImmobilier.SocieteId == societeId.Value,
                cancellationToken);

        if (charge == null)
        {
            return NotFound(new
            {
                message = "Charge introuvable."
            });
        }

        charge.EstSupprime = true;
        charge.DateSuppression = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Charge supprimée avec succès."
        });
    }

    // ============================================================
    // VALIDATION DES DONNÉES D'UNE CHARGE
    // ============================================================
    private static string? ValiderCharge(
        DateTime dateDepense,
        TypeCharge typeCharge,
        string? description,
        decimal montantTTC,
        decimal? montantHT,
        decimal? montantTVA,
        string? referenceFacture,
        string? nomFournisseur,
        string? numeroContribuableFournisseur,
        string? cheminJustificatif,
        string? observations)
    {
        if (dateDepense == default)
            return "La date de dépense est obligatoire.";

        if (!Enum.IsDefined(typeof(TypeCharge), typeCharge))
            return "Le type de charge est invalide.";

        if (string.IsNullOrWhiteSpace(description))
            return "La description est obligatoire.";

        if (description.Trim().Length > 2000)
            return "La description ne doit pas dépasser 2000 caractères.";

        if (montantTTC <= 0)
            return "Le montant TTC doit être supérieur à zéro.";

        if (montantHT.HasValue && montantHT.Value < 0)
            return "Le montant HT ne peut pas être négatif.";

        if (montantTVA.HasValue && montantTVA.Value < 0)
            return "Le montant de TVA ne peut pas être négatif.";

        if (montantHT.HasValue &&
            montantTVA.HasValue &&
            montantHT.Value + montantTVA.Value > montantTTC + 0.01m)
        {
            return "Le montant HT et la TVA ne peuvent pas dépasser le montant TTC.";
        }

        if (DepasseLongueur(referenceFacture, 100))
            return "La référence de facture ne doit pas dépasser 100 caractères.";

        if (DepasseLongueur(nomFournisseur, 200))
            return "Le nom du fournisseur ne doit pas dépasser 200 caractères.";

        if (DepasseLongueur(numeroContribuableFournisseur, 100))
            return "Le numéro de contribuable du fournisseur ne doit pas dépasser 100 caractères.";

        if (DepasseLongueur(cheminJustificatif, 1000))
            return "Le chemin du justificatif ne doit pas dépasser 1000 caractères.";

        if (DepasseLongueur(observations, 2000))
            return "Les observations ne doivent pas dépasser 2000 caractères.";

        return null;
    }

    // ============================================================
    // VALIDATION D'UN PAIEMENT
    // ============================================================
    private static string? ValiderPaiement(
        CreerPaiementChargeBienRequest request)
    {
        if (request.MontantPaye <= 0)
            return "Le montant payé doit être supérieur à zéro.";

        if (request.DatePaiement == default)
            return "La date du paiement est obligatoire.";

        if (!Enum.IsDefined(typeof(ModePaiement), request.ModePaiement))
            return "Le mode de paiement est invalide.";

        if (DepasseLongueur(request.ReferencePaiement, 200))
            return "La référence du paiement ne doit pas dépasser 200 caractères.";

        if (DepasseLongueur(request.CheminJustificatif, 1000))
            return "Le chemin du justificatif ne doit pas dépasser 1000 caractères.";

        if (DepasseLongueur(request.Observations, 2000))
            return "Les observations ne doivent pas dépasser 2000 caractères.";

        return null;
    }

    private static bool DepasseLongueur(
        string? valeur,
        int longueurMax)
    {
        return !string.IsNullOrWhiteSpace(valeur) &&
               valeur.Trim().Length > longueurMax;
    }

    // ============================================================
    // UTILITAIRES
    // ============================================================
    private Guid? GetSocieteId()
    {
        var claim = User.FindFirst("SocieteId")?.Value;

        return Guid.TryParse(claim, out var societeId)
            ? societeId
            : null;
    }

    private static string? NettoyerTexte(string? valeur)
    {
        return string.IsNullOrWhiteSpace(valeur)
            ? null
            : valeur.Trim();
    }
}

// ============================================================
// DTO DE CONSULTATION D'UNE CHARGE
// ============================================================
public class ChargeBienListeDto
{
    public Guid Id { get; set; }

    public Guid BienImmobilierId { get; set; }
    public string NomBienImmobilier { get; set; } = string.Empty;

    public Guid? UniteLocativeId { get; set; }
    public string? ReferenceUnite { get; set; }

    public DateTime DateDepense { get; set; }
    public DateTime? DateFacture { get; set; }

    public TypeCharge TypeCharge { get; set; }
    public string Description { get; set; } = string.Empty;

    public string? NomFournisseur { get; set; }
    public string? NumeroContribuableFournisseur { get; set; }

    public decimal MontantTTC { get; set; }
    public decimal? MontantHT { get; set; }
    public decimal? MontantTVA { get; set; }

    public decimal MontantTotalPaye { get; set; }
    public decimal SoldeRestant { get; set; }

    public List<PaiementChargeBienDto> Paiements { get; set; } = new();

    public string? ReferenceFacture { get; set; }
    public string? CheminJustificatif { get; set; }

    public StatutDeductibilite StatutDeductibilite { get; set; }

    public decimal? MontantDeductibleFiscalement { get; set; }

    public string? JustificationNonDeductibilite { get; set; }

    public DateTime? DateValidationFiscale { get; set; }

    public string? Observations { get; set; }

    public DateTime DateCreation { get; set; }
}

// ============================================================
// DTO DE CONSULTATION D'UN PAIEMENT
// ============================================================
public class PaiementChargeBienDto
{
    public Guid Id { get; set; }

    public decimal MontantPaye { get; set; }
    public DateTime DatePaiement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }
    public string? CheminJustificatif { get; set; }
    public string? Observations { get; set; }

    public DateTime DateCreation { get; set; }
}

// ============================================================
// DTO DE CRÉATION D'UNE CHARGE
// ============================================================
public class CreerChargeBienRequest
{
    public Guid BienImmobilierId { get; set; }
    public Guid? UniteLocativeId { get; set; }

    public DateTime DateDepense { get; set; }
    public DateTime? DateFacture { get; set; }

    public TypeCharge TypeCharge { get; set; }
    public string Description { get; set; } = string.Empty;

    public string? NomFournisseur { get; set; }
    public string? NumeroContribuableFournisseur { get; set; }

    public decimal MontantTTC { get; set; }
    public decimal? MontantHT { get; set; }
    public decimal? MontantTVA { get; set; }

    public string? ReferenceFacture { get; set; }
    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}

// ============================================================
// DTO DE MODIFICATION D'UNE CHARGE
// ============================================================
public class ModifierChargeBienRequest : CreerChargeBienRequest
{
}

// ============================================================
// DTO DE CRÉATION D'UN PAIEMENT
// ============================================================
public class CreerPaiementChargeBienRequest
{
    public decimal MontantPaye { get; set; }

    public DateTime DatePaiement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }
    public string? CheminJustificatif { get; set; }
    public string? Observations { get; set; }
}

// ============================================================
// DTO DE QUALIFICATION FISCALE
// ============================================================
public class QualifierChargeBienRequest
{
    public StatutDeductibilite StatutDeductibilite { get; set; }

    public decimal? MontantDeductibleFiscalement { get; set; }

    public string? JustificationNonDeductibilite { get; set; }
}
