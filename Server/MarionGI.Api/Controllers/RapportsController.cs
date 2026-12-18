using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Enums;
using MarionGI.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;

namespace MarionGI.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(
    Roles =
        TextesMessages.DroitAdministrateur + "," +
        TextesMessages.DroitGestionnaire + "," +
        TextesMessages.DroitProprietaire)]
public class RapportsController : ControllerBase
{
    private readonly MarionDbContext _context;
    private readonly IRapportPdfService _rapportPdfService;
    private readonly IRapportEncaissementRecouvrementService _rapportEncaissementRecouvrementService;
    private readonly ILogger<RapportsController> _logger;

    public RapportsController(
        MarionDbContext context,
        IRapportPdfService rapportPdfService,
        IRapportEncaissementRecouvrementService rapportEncaissementRecouvrementService,
        ILogger<RapportsController> logger)
    {
        _context = context;
        _rapportPdfService = rapportPdfService;
        _rapportEncaissementRecouvrementService =
            rapportEncaissementRecouvrementService;
        _logger = logger;
    }

    // ============================================================
    // 1. DASHBOARD / KPI
    // ============================================================


    [HttpGet("dashboard-kpi")]
    public async Task<IActionResult> GetKpis()
    {
        try
        {
            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            var maintenant = DateTime.UtcNow;

            // ========================================================
            // PÉRIODE ANNUELLE : DU 1ER JANVIER AU 31 DÉCEMBRE
            // ========================================================

            var anneeEnCours = maintenant.Year;

            var debutAnnee = new DateTime(
                anneeEnCours,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

            var debutAnneeSuivante =
                debutAnnee.AddYears(1);

            // ========================================================
            // PÉRIODE MENSUELLE : CONSERVÉE POUR LES IMPAYÉS
            // ========================================================

            var debutMois = new DateTime(
                maintenant.Year,
                maintenant.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

            var debutMoisSuivant =
                debutMois.AddMonths(1);

            // ========================================================
            // 1. BIENS
            // ========================================================

            var totalBiens =
                await _context.BiensImmobiliers
                    .AsNoTracking()
                    .Where(b =>
                        !b.EstSupprime &&
                        b.SocieteId == societeId.Value)
                    .CountAsync();

            // ========================================================
            // 2. UNITÉS
            // ========================================================

            var totalUnites =
                await _context.UnitesLocatives
                    .AsNoTracking()
                    .Where(u =>
                        !u.EstSupprime &&
                        u.BienImmobilier != null &&
                        !u.BienImmobilier.EstSupprime &&
                        u.BienImmobilier.SocieteId ==
                            societeId.Value)
                    .CountAsync();

            // Une unité est louée si :
            // - son statut enregistré est Loue ;
            // - OU elle possède au moins un contrat actif.

            var unitesLouees =
                await _context.UnitesLocatives
                    .AsNoTracking()
                    .Where(u =>
                        !u.EstSupprime &&
                        u.BienImmobilier != null &&
                        !u.BienImmobilier.EstSupprime &&
                        u.BienImmobilier.SocieteId ==
                            societeId.Value &&
                        (
                            u.Statut == StatutDisponibilite.Loue ||
                            u.Contrats.Any(c =>
                                !c.EstSupprime &&
                                c.Statut == StatutContrat.Actif)
                        ))
                    .CountAsync();

            // Une unité est disponible uniquement si :
            // - son statut enregistré est Disponible ;
            // - ET elle ne possède aucun contrat actif.

            var unitesDisponibles =
                await _context.UnitesLocatives
                    .AsNoTracking()
                    .Where(u =>
                        !u.EstSupprime &&
                        u.BienImmobilier != null &&
                        !u.BienImmobilier.EstSupprime &&
                        u.BienImmobilier.SocieteId ==
                            societeId.Value &&
                        u.Statut == StatutDisponibilite.Disponible &&
                        !u.Contrats.Any(c =>
                            !c.EstSupprime &&
                            c.Statut == StatutContrat.Actif))
                    .CountAsync();

            var tauxOccupation =
                totalUnites > 0
                    ? (double)unitesLouees / totalUnites * 100
                    : 0;

            // ========================================================
            // 3. ENCAISSEMENTS DE L'ANNÉE PAR TYPE DE PAIEMENT
            // ========================================================
            // Une seule requête SQL regroupe les paiements confirmés
            // de l'année par type : Loyer, ChargesLocatives et Caution.
            // ========================================================

            var totauxEncaissementsAnnee =
                await _context.Paiements
                    .AsNoTracking()
                    .Where(p =>
                        !p.EstSupprime &&
                        p.StatutTransaction ==
                            StatutTransaction.Confirme &&
                        p.Contrat != null &&
                        !p.Contrat.EstSupprime &&
                        p.Contrat.UniteLocative != null &&
                        !p.Contrat.UniteLocative.EstSupprime &&
                        p.Contrat.UniteLocative.BienImmobilier != null &&
                        !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                        p.Contrat.UniteLocative.BienImmobilier.SocieteId ==
                            societeId.Value &&
                        p.DatePaiement >= debutAnnee &&
                        p.DatePaiement < debutAnneeSuivante)
                    .GroupBy(p => p.TypePaiement)
                    .Select(g => new
                    {
                        TypePaiement = g.Key,
                        Total = g.Sum(p => p.Montant),
                        NombrePaiements = g.Count()
                    })
                    .ToListAsync();

            // Total des loyers encaissés durant l'année.

            var encaissementsLoyersAnnee =
                totauxEncaissementsAnnee
                    .FirstOrDefault(x =>
                        x.TypePaiement == TypePaiement.Loyer)
                    ?.Total ?? 0m;

            // Total des charges locatives encaissées durant l'année.

            var encaissementsChargesAnnee =
                totauxEncaissementsAnnee
                    .FirstOrDefault(x =>
                        x.TypePaiement == TypePaiement.ChargesLocatives)
                    ?.Total ?? 0m;

            // Total des cautions encaissées durant l'année.

            var encaissementsCautionsAnnee =
                totauxEncaissementsAnnee
                    .FirstOrDefault(x =>
                        x.TypePaiement == TypePaiement.Caution)
                    ?.Total ?? 0m;

            // ========================================================
            // 4. ÉVOLUTION DES LOYERS ENCAISSÉS DE JANVIER À DÉCEMBRE
            // ========================================================
            // Le graphique reste consacré aux loyers.
            // Une seule requête SQL récupère les paiements de l'année.
            // ========================================================

            var paiementsGraphique =
                await _context.Paiements
                    .AsNoTracking()
                    .Where(p =>
                        !p.EstSupprime &&
                        p.StatutTransaction ==
                            StatutTransaction.Confirme &&
                        p.TypePaiement == TypePaiement.Loyer &&
                        p.Contrat != null &&
                        !p.Contrat.EstSupprime &&
                        p.Contrat.UniteLocative != null &&
                        !p.Contrat.UniteLocative.EstSupprime &&
                        p.Contrat.UniteLocative.BienImmobilier != null &&
                        !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                        p.Contrat.UniteLocative.BienImmobilier.SocieteId ==
                            societeId.Value &&
                        p.DatePaiement >= debutAnnee &&
                        p.DatePaiement < debutAnneeSuivante)
                    .Select(p => new
                    {
                        p.DatePaiement,
                        p.Montant
                    })
                    .ToListAsync();

            var labels = new List<string>();
            var datasets = new List<decimal>();

            for (var i = 0; i < 12; i++)
            {
                var mois =
                    debutAnnee.AddMonths(i);

                var moisSuivant =
                    mois.AddMonths(1);

                labels.Add(
                    mois.ToString(
                        "MMM",
                        new CultureInfo("fr-FR")));

                var totalMois =
                    paiementsGraphique
                        .Where(p =>
                            p.DatePaiement >= mois &&
                            p.DatePaiement < moisSuivant)
                        .Sum(p => p.Montant);

                datasets.Add(totalMois);
            }

            // ========================================================
            // 5. CONTRATS
            // ========================================================

            var contrats =
                await _context.Contrats
                    .AsNoTracking()
                    .Include(c => c.UniteLocative)
                        .ThenInclude(u => u.BienImmobilier)
                    .Include(c => c.Locataire)
                    .Include(c => c.Paiements)
                    .Where(c =>
                        !c.EstSupprime &&
                        c.UniteLocative != null &&
                        !c.UniteLocative.EstSupprime &&
                        c.UniteLocative.BienImmobilier != null &&
                        !c.UniteLocative.BienImmobilier.EstSupprime &&
                        c.UniteLocative.BienImmobilier.SocieteId ==
                            societeId.Value)
                    .ToListAsync();

            // ========================================================
            // 6. ALERTES
            // ========================================================

            var alertes = new List<object>();

            // ========================================================
            // 6.1 CONTRATS EXPIRÉS
            // ========================================================

            var contratsExpires =
                contrats
                    .Where(c =>
                        c.Statut == StatutContrat.Actif &&
                        c.DateFin < maintenant)
                    .OrderBy(c => c.DateFin)
                    .ToList();

            foreach (var contrat in contratsExpires)
            {
                var joursDepuisExpiration =
                    (maintenant.Date -
                     contrat.DateFin.Date).Days;

                var uniteReference =
                    contrat.UniteLocative?.Reference
                    ?? TextesMessages.NonApplique;

                var bienNom =
                    contrat.UniteLocative?
                        .BienImmobilier?
                        .Nom
                    ?? TextesMessages.NonApplique;

                var locataireNom =
                    contrat.Locataire == null
                        ? TextesMessages.NonApplique
                        : $"{contrat.Locataire.Prenom} " +
                          $"{contrat.Locataire.Nom}";

                alertes.Add(new
                {
                    Id = contrat.Id,

                    Titre = "Contrat expiré",

                    Message =
                        $"Le contrat de l'unité " +
                        $"{uniteReference} de l'immeuble " +
                        $"{bienNom} est expiré depuis " +
                        $"{joursDepuisExpiration} jour(s). " +
                        $"Locataire : {locataireNom}.",

                    Severite = "danger",

                    Type = "ContratExpire",

                    ContratId = contrat.Id,

                    UniteReference = uniteReference,

                    BienNom = bienNom,

                    DateFin = contrat.DateFin,

                    JoursDepuisExpiration =
                        joursDepuisExpiration
                });
            }

            // ========================================================
            // 6.2 CONTRATS BIENTÔT EXPIRÉS
            // ========================================================

            var dateLimiteAlerte =
                maintenant.AddDays(30);

            var contratsBientotExpires =
                contrats
                    .Where(c =>
                        c.Statut == StatutContrat.Actif &&
                        c.DateFin >= maintenant &&
                        c.DateFin <= dateLimiteAlerte)
                    .OrderBy(c => c.DateFin)
                    .ToList();

            foreach (var contrat in contratsBientotExpires)
            {
                var joursAvantExpiration =
                    (contrat.DateFin.Date -
                     maintenant.Date).Days;

                var uniteReference =
                    contrat.UniteLocative?.Reference
                    ?? TextesMessages.NonApplique;

                var bienNom =
                    contrat.UniteLocative?
                        .BienImmobilier?
                        .Nom
                    ?? TextesMessages.NonApplique;

                var locataireNom =
                    contrat.Locataire == null
                        ? TextesMessages.NonApplique
                        : $"{contrat.Locataire.Prenom} " +
                          $"{contrat.Locataire.Nom}";

                alertes.Add(new
                {
                    Id = contrat.Id,

                    Titre = "Contrat bientôt expiré",

                    Message =
                        $"Le contrat de l'unité " +
                        $"{uniteReference} de l'immeuble " +
                        $"{bienNom} expire dans " +
                        $"{joursAvantExpiration} jour(s). " +
                        $"Locataire : {locataireNom}.",

                    Severite =
                        joursAvantExpiration <= 7
                            ? "warning"
                            : "info",

                    Type = "ContratBientotExpire",

                    ContratId = contrat.Id,

                    UniteReference = uniteReference,

                    BienNom = bienNom,

                    DateFin = contrat.DateFin,

                    JoursAvantExpiration =
                        joursAvantExpiration
                });
            }

            // ========================================================
            // 7. IMPAYÉS DU MOIS
            // ========================================================

            var contratsActifs =
                contrats
                    .Where(c =>
                        c.Statut ==
                            StatutContrat.Actif &&
                        c.DateDebut <= maintenant &&
                        c.DateFin >= maintenant)
                    .ToList();

            var impayes =
                ConstruireImpayes(
                    contratsActifs,
                    debutMois,
                    debutMoisSuivant,
                    maintenant);

            foreach (var impaye in impayes)
            {
                alertes.Add(
                    new
                    {
                        Id = impaye.ContratId,

                        Titre =
                            impaye.MontantPaye > 0
                                ? "Loyer partiellement payé"
                                : "Loyer en retard",

                        Message =
                            $"Le loyer de l'unité " +
                            $"{impaye.UniteReference} " +
                            $"de l'immeuble " +
                            $"{impaye.BienNom} présente " +
                            $"un solde de " +
                            $"{impaye.Solde:N0} FCFA. " +
                            $"Retard : " +
                            $"{impaye.JoursDeRetard} jour(s). " +
                            $"Locataire : " +
                            $"{impaye.LocataireNom}.",

                        Severite = "danger",

                        Type = "Impayé",

                        ContratId =
                            impaye.ContratId,

                        UniteReference =
                            impaye.UniteReference,

                        BienNom =
                            impaye.BienNom,

                        MontantLoyer =
                            impaye.MontantLoyer,

                        MontantPaye =
                            impaye.MontantPaye,

                        Solde =
                            impaye.Solde,

                        DateLimite =
                            impaye.DateLimite,

                        JoursDeRetard =
                            impaye.JoursDeRetard
                    });
            }

            // ========================================================
            // 8. TRI DES ALERTES
            // ========================================================

            alertes =
                alertes
                    .OrderByDescending(a =>
                    {
                        var severite =
                            a.GetType()
                                .GetProperty("Severite")
                                ?.GetValue(a)
                                ?.ToString();

                        return severite switch
                        {
                            "danger" => 3,
                            "warning" => 2,
                            _ => 1
                        };
                    })
                    .ToList();

            // ========================================================
            // 9. DERNIÈRES UNITÉS
            // ========================================================

            var dernieresUnites =
                await _context.UnitesLocatives
                    .AsNoTracking()
                    .Where(u =>
                        !u.EstSupprime &&
                        u.BienImmobilier != null &&
                        !u.BienImmobilier.EstSupprime &&
                        u.BienImmobilier.SocieteId ==
                            societeId.Value)
                    .OrderByDescending(u => u.DateCreation)
                    .Take(5)
                    .Select(u => new
                    {
                        u.Id,
                        u.Reference,
                        u.Type,
                        u.Superficie,
                        u.Loyer,

                        Statut =
                            u.Contrats.Any(c =>
                                !c.EstSupprime &&
                                c.Statut == StatutContrat.Actif)
                                ? StatutDisponibilite.Loue
                                : u.Statut,

                        u.DateCreation,

                        Bien = new
                        {
                            u.BienImmobilier!.Id,
                            u.BienImmobilier.Reference,
                            u.BienImmobilier.Nom
                        }
                    })
                    .ToListAsync();

            // ========================================================
            // 10. STATISTIQUES CONTRATS
            // ========================================================

            var contratsActifsCount =
                contrats.Count(c =>
                    c.Statut ==
                        StatutContrat.Actif &&
                    c.DateDebut <= maintenant &&
                    c.DateFin >= maintenant);

            var contratsExpiresCount =
                contrats.Count(c =>
                    c.Statut ==
                        StatutContrat.Actif &&
                    c.DateFin < maintenant);

            // ========================================================
            // 11. RÉPONSE
            // ========================================================

            return Ok(new
            {
                TotalBiens = totalBiens,

                TotalUnites = totalUnites,

                UnitesLouees = unitesLouees,

                UnitesDisponibles = unitesDisponibles,

                TauxOccupation =
                    Math.Round(
                        tauxOccupation,
                        2),

                // Année de référence du tableau de bord.

                AnneeEnCours = anneeEnCours,

                // Totaux annuels par type de paiement.

                EncaissementsLoyersAnnee =
                    encaissementsLoyersAnnee,

                EncaissementsChargesAnnee =
                    encaissementsChargesAnnee,

                EncaissementsCautionsAnnee =
                    encaissementsCautionsAnnee,

                // Anciennes propriétés conservées pour compatibilité.
                // EncaissementsMois correspond désormais aux loyers annuels.

                EncaissementsLoyersMois =
                    encaissementsLoyersAnnee,

                EncaissementsChargesMois =
                    encaissementsChargesAnnee,

                EncaissementsCautionsMois =
                    encaissementsCautionsAnnee,

                EncaissementsMois =
                    encaissementsLoyersAnnee,

                EncaissementsGraph = new
                {
                    Labels = labels,
                    Datasets = datasets
                },

                ContratsActifs =
                    contratsActifsCount,

                ContratsExpires =
                    contratsExpiresCount,

                NombreImpayes =
                    impayes.Count,

                MontantImpayes =
                    impayes.Sum(i => i.Solde),

                Alertes = alertes,

                Impayes = impayes,

                DernieresUnites = dernieresUnites
            });
        }
        catch (Exception ex)
        {
            return StatusCode(
                500,
                new
                {
                    message =
                        "Erreur interne lors du chargement des KPI.",

                    detail =
                        ex.InnerException?.Message
                        ?? ex.Message
                });
        }
    }


    // ============================================================
    // 2. RAPPORT D'UNE SOCIÉTÉ
    // ============================================================

    [HttpGet("societe/{societeId:guid}")]
    public async Task<IActionResult> GetRapportSociete(
        Guid societeId)
    {
        var societeUtilisateur =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeUtilisateur.HasValue)
        {
            return Forbid();
        }

        if (societeUtilisateur.Value != societeId)
        {
            return Forbid();
        }

        var societe =
            await _context.Societes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    s => s.Id == societeId);

        if (societe == null)
        {
            return NotFound(
                $"La société {societeId} est introuvable.");
        }

        var biens =
            await _context.BiensImmobiliers
                .AsNoTracking()
                .Include(b => b.UnitesLocatives)
                .Where(b =>
                    b.SocieteId == societeId &&
                    !b.EstSupprime)
                .ToListAsync();

        var unites =
            biens
                .SelectMany(b => b.UnitesLocatives)
                .Where(u =>
                    !u.EstSupprime)
                .ToList();

        var uniteIds =
            unites
                .Select(u => u.Id)
                .ToList();

        var contrats =
            await _context.Contrats
                .AsNoTracking()
                .Include(c => c.UniteLocative)
                .Include(c => c.Locataire)
                .Include(c => c.Paiements)
                .Where(c =>
                    !c.EstSupprime &&
                    c.UniteLocative != null &&
                    !c.UniteLocative.EstSupprime &&
                    c.UniteLocative.BienImmobilier != null &&
                    !c.UniteLocative.BienImmobilier.EstSupprime &&
                    uniteIds.Contains(
                        c.UniteLocativeId))
                .ToListAsync();

        var paiements =
            contrats
                .SelectMany(c => c.Paiements ?? [])
                .Where(p =>
                    !p.EstSupprime &&
                    p.StatutTransaction ==
                        StatutTransaction.Confirme)
                .ToList();

        var totalUnites =
            unites.Count;

        var unitesLouees =
            unites.Count(u =>
                u.Statut ==
                    StatutDisponibilite.Loue);

        var unitesDisponibles =
            unites.Count(u =>
                u.Statut ==
                    StatutDisponibilite.Disponible);

        var tauxOccupation =
            totalUnites > 0
                ? (double)unitesLouees /
                  totalUnites * 100
                : 0;

        var maintenant =
            DateTime.UtcNow;

        var debutMois =
            new DateTime(
                maintenant.Year,
                maintenant.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        var debutMoisSuivant =
            debutMois.AddMonths(1);

        var encaissementsMois =
            paiements
                .Where(p =>
                    p.DatePaiement >= debutMois &&
                    p.DatePaiement < debutMoisSuivant)
                .Sum(p => p.Montant);

        var contratsActifs =
            contrats
                .Where(c =>
                    c.Statut ==
                        StatutContrat.Actif &&
                    c.DateDebut <= maintenant &&
                    c.DateFin >= maintenant)
                .ToList();

        var impayes =
            ConstruireImpayes(
                contratsActifs,
                debutMois,
                debutMoisSuivant,
                maintenant);

        return Ok(new
        {
            Societe = new
            {
                societe.Id,
                societe.Nom,
                societe.NumeroEntreprise,
                societe.Adresse,
                societe.Ville,
                societe.CodePostal,
                societe.Telephone,
                societe.Email
            },

            Statistiques = new
            {
                NombreBiens =
                    biens.Count,

                NombreUnites =
                    totalUnites,

                UnitesLouees =
                    unitesLouees,

                UnitesDisponibles =
                    unitesDisponibles,

                TauxOccupation =
                    Math.Round(
                        tauxOccupation,
                        2),

                NombreContratsActifs =
                    contratsActifs.Count,

                NombreImpayes =
                    impayes.Count,

                MontantImpayes =
                    impayes.Sum(i => i.Solde),

                EncaissementsMois =
                    encaissementsMois
            },

            Biens =
                biens.Select(b =>
                {
                    var unitesBien =
                        b.UnitesLocatives
                            .Where(u =>
                                !u.EstSupprime)
                            .ToList();

                    return new
                    {
                        b.Id,
                        b.Reference,
                        b.Nom,
                        b.Type,
                        b.Adresse,
                        b.Ville,
                        b.Quartier,
                        b.Superficie,

                        NombreUnites =
                            unitesBien.Count,

                        UnitesLouees =
                            unitesBien.Count(u =>
                                u.Statut ==
                                StatutDisponibilite.Loue),

                        UnitesDisponibles =
                            unitesBien.Count(u =>
                                u.Statut ==
                                StatutDisponibilite.Disponible)
                    };
                })
                .ToList(),

            Impayes = impayes
        });
    }

    // ============================================================
    // 3. RAPPORT D'UN BIEN IMMOBILIER
    // ============================================================

    [HttpGet("bien/{bienImmobilierId:guid}")]
    public async Task<IActionResult> GetRapportBien(
        Guid bienImmobilierId)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue)
        {
            return Forbid();
        }

        var bien =
            await _context.BiensImmobiliers
                .AsNoTracking()
                .Include(b => b.Societe)
                .Include(b => b.UnitesLocatives)
                .FirstOrDefaultAsync(b =>
                    b.Id == bienImmobilierId &&
                    !b.EstSupprime &&
                    b.SocieteId ==
                        societeId.Value);

        if (bien == null)
        {
            return NotFound(
                $"Le bien immobilier {bienImmobilierId} " +
                $"est introuvable.");
        }

        var unites =
            bien.UnitesLocatives
                .Where(u =>
                    !u.EstSupprime)
                .ToList();

        var uniteIds =
            unites
                .Select(u => u.Id)
                .ToList();

        var contrats =
            await _context.Contrats
                .AsNoTracking()
                .Include(c => c.UniteLocative)
                .Include(c => c.Locataire)
                .Include(c => c.Paiements)
                .Where(c =>
                    !c.EstSupprime &&
                    c.UniteLocative != null &&
                    !c.UniteLocative.EstSupprime &&
                    c.UniteLocative.BienImmobilier != null &&
                    !c.UniteLocative.BienImmobilier.EstSupprime &&
                    uniteIds.Contains(
                        c.UniteLocativeId))
                .ToListAsync();

        var paiements =
            contrats
                .SelectMany(c => c.Paiements ?? [])
                .Where(p =>
                    !p.EstSupprime &&
                    p.StatutTransaction ==
                        StatutTransaction.Confirme)
                .ToList();

        var totalUnites =
            unites.Count;

        var unitesLouees =
            unites.Count(u =>
                u.Statut ==
                    StatutDisponibilite.Loue);

        var unitesDisponibles =
            unites.Count(u =>
                u.Statut ==
                    StatutDisponibilite.Disponible);

        var tauxOccupation =
            totalUnites > 0
                ? (double)unitesLouees /
                  totalUnites * 100
                : 0;

        var maintenant =
            DateTime.UtcNow;

        var debutMois =
            new DateTime(
                maintenant.Year,
                maintenant.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        var debutMoisSuivant =
            debutMois.AddMonths(1);

        var encaissementsMois =
            paiements
                .Where(p =>
                    p.DatePaiement >= debutMois &&
                    p.DatePaiement < debutMoisSuivant)
                .Sum(p => p.Montant);

        var loyersMensuels =
            unites
                .Where(u =>
                    u.Statut ==
                        StatutDisponibilite.Loue)
                .Sum(u => u.Loyer);

        var contratsActifs =
            contrats
                .Where(c =>
                    c.Statut ==
                        StatutContrat.Actif &&
                    c.DateDebut <= maintenant &&
                    c.DateFin >= maintenant)
                .ToList();

        return Ok(new
        {
            Societe =
                bien.Societe == null
                    ? null
                    : new
                    {
                        bien.Societe.Id,
                        bien.Societe.Nom
                    },

            Bien = new
            {
                bien.Id,
                bien.Reference,
                bien.Nom,
                bien.Type,
                bien.Adresse,
                bien.Ville,
                bien.Quartier,
                bien.Superficie
            },

            Statistiques = new
            {
                NombreUnites =
                    totalUnites,

                UnitesLouees =
                    unitesLouees,

                UnitesDisponibles =
                    unitesDisponibles,

                TauxOccupation =
                    Math.Round(
                        tauxOccupation,
                        2),

                LoyersMensuels =
                    loyersMensuels,

                EncaissementsMois =
                    encaissementsMois,

                ContratsActifs =
                    contratsActifs.Count
            },

            Unites =
                unites.Select(u =>
                {
                    var contratActif =
                        contrats.FirstOrDefault(c =>
                            c.UniteLocativeId ==
                                u.Id &&
                            c.Statut ==
                                StatutContrat.Actif &&
                            c.DateDebut <= maintenant &&
                            c.DateFin >= maintenant);

                    return new
                    {
                        u.Id,
                        u.Reference,
                        u.Type,
                        u.Superficie,
                        u.Loyer,
                        u.Statut,

                        ContratActif =
                            contratActif == null
                                ? null
                                : new
                                {
                                    contratActif.Id,
                                    contratActif.DateDebut,
                                    contratActif.DateFin,
                                    contratActif.MontantLoyer,

                                    Locataire =
                                        contratActif.Locataire == null
                                            ? null
                                            : new
                                            {
                                                contratActif.Locataire.Id,
                                                contratActif.Locataire.Nom,
                                                contratActif.Locataire.Prenom,
                                                contratActif.Locataire.Telephone
                                            }
                                }
                    };
                })
                .ToList()
        });
    }

    // ============================================================
    // 4. RAPPORT D'UNE UNITÉ LOCATIVE
    // ============================================================

    [HttpGet("unite/{uniteLocativeId:guid}")]
    public async Task<IActionResult> GetRapportUnite(
        Guid uniteLocativeId)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue)
        {
            return Forbid();
        }

        var unite =
            await _context.UnitesLocatives
                .AsNoTracking()
                .Include(u => u.BienImmobilier)
                    .ThenInclude(b => b.Societe)
                .FirstOrDefaultAsync(u =>
                    u.Id == uniteLocativeId &&
                    !u.EstSupprime &&
                    u.BienImmobilier != null &&
                    !u.BienImmobilier.EstSupprime &&
                    u.BienImmobilier.SocieteId ==
                        societeId.Value);

        if (unite == null)
        {
            return NotFound(
                $"L'unité locative {uniteLocativeId} " +
                $"est introuvable.");
        }

        var contrats =
            await _context.Contrats
                .AsNoTracking()
                .Include(c => c.Locataire)
                .Include(c => c.Paiements)
                .Where(c =>
                    c.UniteLocativeId ==
                        uniteLocativeId &&
                    !c.EstSupprime)
                .OrderByDescending(c =>
                    c.DateDebut)
                .ToListAsync();

        var maintenant =
            DateTime.UtcNow;

        var contratActif =
            contrats.FirstOrDefault(c =>
                c.Statut ==
                    StatutContrat.Actif &&
                c.DateDebut <= maintenant &&
                c.DateFin >= maintenant);

        var paiements =
            contrats
                .SelectMany(c => c.Paiements ?? [])
                .Where(p =>
                    !p.EstSupprime &&
                    p.StatutTransaction ==
                        StatutTransaction.Confirme)
                .OrderByDescending(p =>
                    p.DatePaiement)
                .ToList();

        var totalPaye =
            paiements.Sum(p => p.Montant);

        var debutMois =
            new DateTime(
                maintenant.Year,
                maintenant.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        var debutMoisSuivant =
            debutMois.AddMonths(1);

        var paiementMois =
            paiements
                .Where(p =>
                    p.DatePaiement >= debutMois &&
                    p.DatePaiement < debutMoisSuivant)
                .Sum(p => p.Montant);

        var montantLoyerActuel =
            contratActif?.MontantLoyer
            ?? unite.Loyer;

        var impayeMois =
            contratActif == null
                ? 0m
                : Math.Max(
                    0m,
                    montantLoyerActuel -
                    paiementMois);

        return Ok(new
        {
            Societe =
                unite.BienImmobilier?.Societe == null
                    ? null
                    : new
                    {
                        unite.BienImmobilier.Societe.Id,
                        unite.BienImmobilier.Societe.Nom
                    },

            BienImmobilier =
                unite.BienImmobilier == null
                    ? null
                    : new
                    {
                        unite.BienImmobilier.Id,
                        unite.BienImmobilier.Reference,
                        unite.BienImmobilier.Nom,
                        unite.BienImmobilier.Type,
                        unite.BienImmobilier.Adresse,
                        unite.BienImmobilier.Ville,
                        unite.BienImmobilier.Quartier
                    },

            Unite = new
            {
                unite.Id,
                unite.Reference,
                unite.Type,
                unite.Superficie,
                unite.Loyer,
                unite.Statut
            },

            ContratActif =
                contratActif == null
                    ? null
                    : new
                    {
                        contratActif.Id,
                        contratActif.DateDebut,
                        contratActif.DateFin,
                        contratActif.MontantLoyer,
                        contratActif.MontantCaution,
                        contratActif.FrequencePaiement,
                        contratActif.DelaiJoursTolerance,

                        Locataire =
                            contratActif.Locataire == null
                                ? null
                                : new
                                {
                                    contratActif.Locataire.Id,
                                    contratActif.Locataire.Nom,
                                    contratActif.Locataire.Prenom,
                                    contratActif.Locataire.Email,
                                    contratActif.Locataire.Telephone
                                }
                    },

            Statistiques = new
            {
                NombreContrats =
                    contrats.Count,

                TotalPaye =
                    totalPaye,

                PaiementMois =
                    paiementMois,

                LoyerDuMois =
                    montantLoyerActuel,

                SoldeImpayéMois =
                    impayeMois,

                NombrePaiements =
                    paiements.Count
            },

            HistoriquePaiements =
                paiements.Select(p => new
                {
                    p.Id,
                    p.DatePaiement,
                    p.Montant,

                    ModePaiement =
                        p.ModePaiement.ToString(),

                    Statut =
                        p.StatutTransaction.ToString()
                })
        });
    }

    // ============================================================
    // 5. ENCAISSEMENTS PAR MODE
    // ============================================================

    [HttpGet("encaissements-par-mode")]
    public async Task<IActionResult> GetEncaissementsParMode(
        [FromQuery] DateTime? dateDebut,
        [FromQuery] DateTime? dateFin)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue)
        {
            return Forbid();
        }

        if (dateDebut.HasValue &&
            dateFin.HasValue &&
            dateDebut.Value.Date >
            dateFin.Value.Date)
        {
            return BadRequest(
                "La date de début doit être antérieure " +
                "ou égale à la date de fin.");
        }

        var query =
            _context.Paiements
                .AsNoTracking()
                .Where(p =>
                    !p.EstSupprime &&
                    p.StatutTransaction ==
                        StatutTransaction.Confirme &&
                    p.Contrat != null &&
                    !p.Contrat.EstSupprime &&
                    p.Contrat.UniteLocative != null &&
                    !p.Contrat.UniteLocative.EstSupprime &&
                    p.Contrat.UniteLocative.BienImmobilier != null &&
                    !p.Contrat.UniteLocative.BienImmobilier.EstSupprime &&
                    p.Contrat.UniteLocative.BienImmobilier.SocieteId ==
                        societeId.Value);

        if (dateDebut.HasValue)
        {
            var debut =
                dateDebut.Value.Date;

            query = query.Where(
                p => p.DatePaiement >= debut);
        }

        if (dateFin.HasValue)
        {
            var finExclusive =
                dateFin.Value.Date.AddDays(1);

            query = query.Where(
                p => p.DatePaiement < finExclusive);
        }

        var paiements =
            await query
                .OrderByDescending(p =>
                    p.DatePaiement)
                .Select(p => new
                {
                    p.Id,
                    p.DatePaiement,
                    p.Montant,

                    ModePaiement =
                        p.ModePaiement.ToString(),

                    UniteReference =
                        p.Contrat!
                            .UniteLocative!
                            .Reference,

                    BienNom =
                        p.Contrat!
                            .UniteLocative!
                            .BienImmobilier!
                            .Nom,

                    BienReference =
                        p.Contrat!
                            .UniteLocative!
                            .BienImmobilier!
                            .Reference,

                    LocataireNom =
                        p.Contrat!.Locataire != null
                            ? p.Contrat.Locataire.Prenom +
                              " " +
                              p.Contrat.Locataire.Nom
                            : TextesMessages.NonApplique
                })
                .ToListAsync();

        var groupes =
            paiements
                .GroupBy(p =>
                    p.ModePaiement)
                .Select(g => new
                {
                    ModePaiement =
                        g.Key,

                    TotalRecette =
                        g.Sum(x => x.Montant),

                    NombreTransactions =
                        g.Count(),

                    Details =
                        g.ToList()
                })
                .OrderByDescending(g =>
                    g.TotalRecette)
                .ToList();

        return Ok(new
        {
            DateDebut = dateDebut,
            DateFin = dateFin,

            Total =
                paiements.Sum(p =>
                    p.Montant),

            NombreTransactions =
                paiements.Count,

            ParMode = groupes
        });
    }

    // ============================================================
    // 6. HISTORIQUE LOCATAIRE
    // ============================================================

    [HttpGet("historique-locataire/{locataireId:guid}")]
    public async Task<IActionResult>
        GetHistoriquePaiementsLocataire(
            Guid locataireId)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue)
        {
            return Forbid();
        }

        // ========================================================
        // Vérification de l'utilisateur
        // ========================================================

        var locataire =
            await _context.Utilisateurs
                .AsNoTracking()
                .Where(u =>
                    u.Id == locataireId &&
                    !u.EstSupprime)
                .Select(u => new
                {
                    u.Id,
                    u.Prenom,
                    u.Nom,
                    u.Email,
                    u.Telephone
                })
                .FirstOrDefaultAsync();

        if (locataire == null)
        {
            return NotFound(
                TextesMessages.LocataireIntrouvable);
        }

        // ========================================================
        // Contrats du locataire dans la société courante
        // ========================================================

        var contratsLocataire =
            await _context.Contrats
                .AsNoTracking()
                .Where(c =>
                    !c.EstSupprime &&
                    c.LocataireId ==
                        locataireId &&
                    c.UniteLocative != null &&
                    !c.UniteLocative.EstSupprime &&
                    c.UniteLocative.BienImmobilier != null &&
                    !c.UniteLocative.BienImmobilier.EstSupprime &&
                    c.UniteLocative.BienImmobilier.SocieteId ==
                        societeId.Value)
                .Select(c => c.Id)
                .ToListAsync();

        if (contratsLocataire.Count == 0)
        {
            return Forbid();
        }

        // ========================================================
        // Paiements
        // ========================================================

        var paiements =
            await _context.Paiements
                .AsNoTracking()
                .Where(p =>
                    !p.EstSupprime &&
                    p.Contrat != null &&
                    !p.Contrat.EstSupprime &&
                    contratsLocataire.Contains(
                        p.Contrat.Id))
                .OrderByDescending(p =>
                    p.DatePaiement)
                .Select(p => new
                {
                    p.Id,
                    p.DatePaiement,
                    p.Montant,

                    Statut =
                        p.StatutTransaction.ToString(),

                    ModePaiement =
                        p.ModePaiement.ToString(),

                    NumeroQuittance =
                        p.NumeroQuittance,

                    UniteReference =
                        p.Contrat!
                            .UniteLocative!
                            .Reference,

                    BienNom =
                        p.Contrat!
                            .UniteLocative!
                            .BienImmobilier!
                            .Nom,

                    BienReference =
                        p.Contrat!
                            .UniteLocative!
                            .BienImmobilier!
                            .Reference
                })
                .ToListAsync();

        var totalVersements =
            paiements
                .Where(p =>
                    p.Statut ==
                    StatutTransaction.Confirme.ToString())
                .Sum(p => p.Montant);

        return Ok(new
        {
            Locataire = locataire,

            TotalVersements =
                totalVersements,

            NombrePaiements =
                paiements.Count,

            Historique =
                paiements
        });
    }

    // ============================================================
    // 7. RAPPORT DES CONTRATS
    // ============================================================

    [HttpGet("contrats")]
    public async Task<IActionResult> GetRapportContrats(
    [FromQuery] StatutContrat? statut)
    {
        var societeId =
            await GetSocieteIdUtilisateurConnecteAsync();

        if (!societeId.HasValue)
        {
            return Forbid();
        }

        var aujourdHui = DateTime.UtcNow.Date;

        var query =
            _context.Contrats
                .AsNoTracking()
                .Where(c =>
                    !c.EstSupprime &&
                    c.UniteLocative != null &&
                    !c.UniteLocative.EstSupprime &&
                    c.UniteLocative.BienImmobilier != null &&
                    !c.UniteLocative.BienImmobilier.EstSupprime &&
                    c.UniteLocative.BienImmobilier.SocieteId ==
                        societeId.Value);

        // Filtre facultatif par statut officiel du contrat.
        if (statut.HasValue)
        {
            query = query.Where(c =>
                c.Statut == statut.Value);
        }

        var contrats =
            await query
                .OrderByDescending(c => c.DateDebut)
                .Select(c => new
                {
                    c.Id,

                    // Informations sur l'unité locative.
                    UniteReference =
                        c.UniteLocative!.Reference,

                    // Informations sur le bien immobilier.
                    BienNom =
                        c.UniteLocative.BienImmobilier!.Nom,

                    BienReference =
                        c.UniteLocative.BienImmobilier!.Reference,

                    BienAdresse =
                        c.UniteLocative.BienImmobilier!.Adresse,

                    // Informations sur le locataire.
                    LocataireNom = c.Locataire != null
                        ? c.Locataire.Prenom + " " + c.Locataire.Nom
                        : TextesMessages.NonApplique,

                    // Dates contractuelles.
                    c.DateDebut,
                    c.DateFin,
                    c.DateResiliation,

                    // Informations financières.
                    c.MontantLoyer,
                    c.MontantCaution,

                    // Statut officiel.
                    StatutContrat = c.Statut.ToString(),

                    // Le contrat est officiellement résilié.
                    EstResilie =
                        c.Statut == StatutContrat.Resilie,

                    // Le contrat est officiellement expiré
                    // ou sa date de fin est dépassée alors
                    // que son statut est encore Actif.
                    EstExpire =
                        c.Statut == StatutContrat.Expire ||
                        (
                            c.Statut == StatutContrat.Actif &&
                            c.DateFin.Date < aujourdHui
                        ),

                    // Nombre de jours avant expiration.
                    JoursAvantExpiration =
                        c.Statut == StatutContrat.Actif &&
                        c.DateFin.Date >= aujourdHui
                            ? EF.Functions.DateDiffDay(
                                aujourdHui,
                                c.DateFin.Date)
                            : 0,

                    // Nombre de jours depuis l'échéance
                    // pour un contrat encore marqué Actif.
                    JoursDepuisExpiration =
                        c.Statut == StatutContrat.Actif &&
                        c.DateFin.Date < aujourdHui
                            ? EF.Functions.DateDiffDay(
                                c.DateFin.Date,
                                aujourdHui)
                            : 0,

                    // Délai de tolérance applicable aux impayés.
                    c.DelaiJoursTolerance
                })
                .ToListAsync();

        return Ok(contrats);
    }

    // ============================================================
    // 8. RAPPORT DES IMPAYÉS
    // ============================================================

    [HttpGet("impayes")]
    public async Task<IActionResult> GetRapportImpayes()
    {
        try
        {
            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            var maintenant =
                DateTime.UtcNow;

            var premierJourMois =
                new DateTime(
                    maintenant.Year,
                    maintenant.Month,
                    1,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc);

            var premierJourMoisSuivant =
                premierJourMois.AddMonths(1);

            var contratsActifs =
                await _context.Contrats
                    .AsNoTracking()
                    .Include(c => c.UniteLocative)
                        .ThenInclude(u =>
                            u.BienImmobilier)
                    .Include(c => c.Locataire)
                    .Include(c => c.Paiements)
                    .Where(c =>
                        c.Statut ==
                            StatutContrat.Actif &&
                        !c.EstSupprime &&
                        c.DateDebut <= maintenant &&
                        c.DateFin >= maintenant &&
                        c.UniteLocative != null &&
                        !c.UniteLocative.EstSupprime &&
                        c.UniteLocative.BienImmobilier != null &&
                        !c.UniteLocative.BienImmobilier.EstSupprime &&
                        c.UniteLocative.BienImmobilier.SocieteId ==
                            societeId.Value)
                    .ToListAsync();

            var impayes =
                ConstruireImpayes(
                    contratsActifs,
                    premierJourMois,
                    premierJourMoisSuivant,
                    maintenant);

            return Ok(new
            {
                NombreImpayes =
                    impayes.Count,

                MontantTotalImpayes =
                    impayes.Sum(i =>
                        i.Solde),

                Impayes =
                    impayes
            });
        }
        catch (Exception ex)
        {
            return StatusCode(
                500,
                new
                {
                    message =
                        "Erreur lors de la génération des impayés.",

                    detail =
                        ex.InnerException?.Message
                        ?? ex.Message
                });
        }
    }

    // ============================================================
    // 9. RAPPORT DES CHARGES ET DÉPENSES IMMOBILIÈRES
    // ============================================================

    [HttpGet("charges-biens")]
    public async Task<IActionResult> GetRapportChargesBiens(
        [FromQuery] DateTime? dateDebut,
        [FromQuery] DateTime? dateFin,
        [FromQuery] Guid? bienImmobilierId,
        [FromQuery] TypeCharge? typeCharge,
        [FromQuery] string? statutPaiement)
    {
        try
        {
            // ========================================================
            // 1. RÉCUPÉRATION DE LA SOCIÉTÉ
            // ========================================================

            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            // ========================================================
            // 2. VALIDATION DES FILTRES
            // ========================================================

            if (dateDebut.HasValue &&
                dateFin.HasValue &&
                dateDebut.Value.Date > dateFin.Value.Date)
            {
                return BadRequest(
                    "La date de début doit être antérieure " +
                    "ou égale à la date de fin.");
            }

            var statutNormalise =
                statutPaiement?.Trim().ToLowerInvariant();

            if (!string.IsNullOrWhiteSpace(statutNormalise) &&
                statutNormalise != "tous" &&
                statutNormalise != "payees" &&
                statutNormalise != "impayees")
            {
                return BadRequest(
                    "Le statut de paiement doit être " +
                    "'Tous', 'Payees' ou 'Impayees'.");
            }

            // ========================================================
            // 3. REQUÊTE DE BASE
            // ========================================================

            var query =
                _context.ChargesBiens
                    .AsNoTracking()
                    .Where(c =>
                        !c.EstSupprime &&
                        c.BienImmobilier != null &&
                        !c.BienImmobilier.EstSupprime &&
                        c.BienImmobilier.SocieteId == societeId.Value);

            // ========================================================
            // 4. FILTRE PAR PÉRIODE
            // La période porte sur la date de la dépense.
            // ========================================================

            if (dateDebut.HasValue)
            {
                var debut = dateDebut.Value.Date;

                query = query.Where(c =>
                    c.DateDepense >= debut);
            }

            if (dateFin.HasValue)
            {
                var finExclusive =
                    dateFin.Value.Date.AddDays(1);

                query = query.Where(c =>
                    c.DateDepense < finExclusive);
            }

            // ========================================================
            // 5. FILTRE PAR IMMEUBLE
            // ========================================================

            if (bienImmobilierId.HasValue)
            {
                query = query.Where(c =>
                    c.BienImmobilierId == bienImmobilierId.Value);
            }

            // ========================================================
            // 6. FILTRE PAR TYPE DE CHARGE
            // ========================================================

            if (typeCharge.HasValue)
            {
                query = query.Where(c =>
                    c.TypeCharge == typeCharge.Value);
            }

            // ========================================================
            // 7. FILTRE PAR STATUT DE PAIEMENT
            //
            // Payees   : dépenses intégralement réglées.
            // Impayees : dépenses non réglées ou partiellement réglées.
            // ========================================================

            if (statutNormalise == "payees")
            {
                query = query.Where(c =>
                    (c.Paiements
                        .Where(p => !p.EstSupprime)
                        .Sum(p => (decimal?)p.MontantPaye) ?? 0m)
                    >= c.MontantTTC);
            }
            else if (statutNormalise == "impayees")
            {
                query = query.Where(c =>
                    (c.Paiements
                        .Where(p => !p.EstSupprime)
                        .Sum(p => (decimal?)p.MontantPaye) ?? 0m)
                    < c.MontantTTC);
            }

            // ========================================================
            // 8. RÉCUPÉRATION DES DÉPENSES ET DE LEURS PAIEMENTS
            // ========================================================

            var charges =
                await query
                    .Include(c => c.BienImmobilier)
                    .Include(c => c.UniteLocative)
                    .Include(c => c.Paiements.Where(p => !p.EstSupprime))
                    .OrderByDescending(c => c.DateDepense)
                    .ToListAsync();

            // ========================================================
            // 9. CONSTRUCTION DES DÉTAILS
            // ========================================================

            var depenses =
                charges.Select(c =>
                {
                    var paiements =
                        c.Paiements
                            .Where(p => !p.EstSupprime)
                            .ToList();

                    var montantPaye =
                        paiements.Sum(p => p.MontantPaye);

                    var montantImpaye =
                        Math.Max(0m, c.MontantTTC - montantPaye);

                    var dateDernierPaiement =
                        paiements
                            .OrderByDescending(p => p.DatePaiement)
                            .Select(p => (DateTime?)p.DatePaiement)
                            .FirstOrDefault();

                    return new DetailChargeBienDto
                    {
                        Id = c.Id,

                        BienImmobilierId =
                            c.BienImmobilierId,

                        ReferenceBien =
                            c.BienImmobilier.Reference,

                        NomBien =
                            c.BienImmobilier.Nom,

                        UniteLocativeId =
                            c.UniteLocativeId,

                        ReferenceUnite =
                            c.UniteLocative != null
                                ? c.UniteLocative.Reference
                                : null,

                        DateDepense =
                            c.DateDepense,

                        TypeCharge =
                            c.TypeCharge,

                        Categorie =
                            ObtenirCategorieCharge(c.TypeCharge),

                        Description =
                            c.Description,

                        NomFournisseur =
                            c.NomFournisseur,

                        MontantTTC =
                            c.MontantTTC,

                        MontantPaye =
                            montantPaye,

                        MontantImpaye =
                            montantImpaye,

                        DatePaiement =
                            dateDernierPaiement,

                        EstPayee =
                            montantImpaye == 0m
                    };
                })
                .ToList();

            // ========================================================
            // 10. SYNTHÈSE FINANCIÈRE
            // ========================================================

            var synthese =
                new SyntheseChargesBiensDto
                {
                    TotalDepenses =
                        depenses.Sum(d => d.MontantTTC),

                    // Somme des décaissements réellement effectués.
                    TotalDepensesPayees =
                        depenses.Sum(d => d.MontantPaye),

                    // Somme des soldes restant à payer.
                    TotalDepensesImpayees =
                        depenses.Sum(d => d.MontantImpaye),

                    NombreDepenses =
                        depenses.Count,

                    // Dépenses intégralement réglées.
                    NombreDepensesPayees =
                        depenses.Count(d => d.EstPayee),

                    // Dépenses non réglées ou partiellement réglées.
                    NombreDepensesImpayees =
                        depenses.Count(d => !d.EstPayee)
                };

            // ========================================================
            // 11. RÉPARTITION PAR CATÉGORIE
            // La répartition porte sur le montant total des dépenses.
            // ========================================================

            var repartitionCategories =
                depenses
                    .GroupBy(d => d.Categorie)
                    .Select(g => new RepartitionCategorieChargeDto
                    {
                        Categorie =
                            g.Key,

                        MontantTotal =
                            g.Sum(d => d.MontantTTC),

                        NombreDepenses =
                            g.Count(),

                        Pourcentage =
                            synthese.TotalDepenses > 0
                                ? Math.Round(
                                    g.Sum(d => d.MontantTTC) /
                                    synthese.TotalDepenses * 100m,
                                    2)
                                : 0m
                    })
                    .OrderByDescending(c => c.MontantTotal)
                    .ToList();

            // ========================================================
            // 12. ÉVOLUTION MENSUELLE
            // Regroupement par date de dépense.
            // Les montants payés et impayés représentent l'état
            // cumulé des dépenses de chaque mois.
            // ========================================================

            var aujourdHui =
                DateTime.UtcNow.Date;

            var debutRapport =
                dateDebut?.Date
                ?? (depenses.Count > 0
                    ? depenses.Min(d => d.DateDepense).Date
                    : aujourdHui);

            var finRapport =
                dateFin?.Date
                ?? (depenses.Count > 0
                    ? depenses.Max(d => d.DateDepense).Date
                    : aujourdHui);

            if (finRapport < debutRapport)
            {
                finRapport = debutRapport;
            }

            var culture =
                new CultureInfo("fr-FR");

            var evolutionMensuelle =
                new List<EvolutionMensuelleChargesDto>();

            var moisCourant =
                new DateTime(
                    debutRapport.Year,
                    debutRapport.Month,
                    1);

            var dernierMois =
                new DateTime(
                    finRapport.Year,
                    finRapport.Month,
                    1);

            while (moisCourant <= dernierMois)
            {
                var depensesMois =
                    depenses
                        .Where(d =>
                            d.DateDepense.Year == moisCourant.Year &&
                            d.DateDepense.Month == moisCourant.Month)
                        .ToList();

                evolutionMensuelle.Add(
                    new EvolutionMensuelleChargesDto
                    {
                        Annee =
                            moisCourant.Year,

                        Mois =
                            moisCourant.Month,

                        LibelleMois =
                            culture.TextInfo.ToTitleCase(
                                moisCourant.ToString(
                                    "MMMM yyyy",
                                    culture)),

                        MontantTotal =
                            depensesMois.Sum(d => d.MontantTTC),

                        MontantPaye =
                            depensesMois.Sum(d => d.MontantPaye),

                        MontantImpaye =
                            depensesMois.Sum(d => d.MontantImpaye)
                    });

                moisCourant =
                    moisCourant.AddMonths(1);
            }

            // ========================================================
            // 13. COMPARAISON DES IMMEUBLES
            // ========================================================

            var comparaisonBiens =
                depenses
                    .GroupBy(d => new
                    {
                        d.BienImmobilierId,
                        d.ReferenceBien,
                        d.NomBien
                    })
                    .Select(g => new ComparaisonChargesBienDto
                    {
                        BienImmobilierId =
                            g.Key.BienImmobilierId,

                        ReferenceBien =
                            g.Key.ReferenceBien,

                        NomBien =
                            g.Key.NomBien,

                        MontantTotal =
                            g.Sum(d => d.MontantTTC),

                        MontantPaye =
                            g.Sum(d => d.MontantPaye),

                        MontantImpaye =
                            g.Sum(d => d.MontantImpaye),

                        NombreDepenses =
                            g.Count()
                    })
                    .OrderByDescending(b => b.MontantTotal)
                    .ToList();

            // ========================================================
            // 14. CONSTRUCTION DU RAPPORT
            // ========================================================

            var rapport =
                new RapportChargesBiensDto
                {
                    DateDebut =
                        debutRapport,

                    DateFin =
                        finRapport,

                    Synthese =
                        synthese,

                    RepartitionCategories =
                        repartitionCategories,

                    EvolutionMensuelle =
                        evolutionMensuelle,

                    ComparaisonBiens =
                        comparaisonBiens,

                    Depenses =
                        depenses
                };

            return Ok(rapport);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la génération du rapport des charges.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message =
                        "Erreur lors de la génération du rapport " +
                        "des charges et dépenses immobilières.",

                    detail =
                        ex.InnerException?.Message ?? ex.Message
                });
        }
    }


    // ============================================================
    // 10. EXPORT PDF
    // ============================================================

    [HttpPost("export-pdf")]
    public async Task<IActionResult> ExporterRapportPdf(
        [FromBody] ExportRapportPdfRequest request)
    {
        try
        {
            // ========================================================
            // 1. VALIDATION
            // ========================================================

            if (request == null)
            {
                return BadRequest(new
                {
                    message = "La requête d'export est obligatoire."
                });
            }

            if (string.IsNullOrWhiteSpace(request.TypeRapport))
            {
                return BadRequest(new
                {
                    message = "Le type de rapport est obligatoire."
                });
            }

            if (string.IsNullOrWhiteSpace(request.TitreRapport))
            {
                return BadRequest(new
                {
                    message = "Le titre du rapport est obligatoire."
                });
            }

            // ========================================================
            // 2. SOCIÉTÉ DE L'UTILISATEUR CONNECTÉ
            // ========================================================

            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            // ========================================================
            // 3. NORMALISATION
            // ========================================================

            var typeNormalise =
                request.TypeRapport
                    .Trim()
                    .ToLowerInvariant();

            var titre =
                request.TitreRapport.Trim();

            var donnees =
                request.Donnees;

            // ========================================================
            // 4. VALIDATION DES DONNÉES
            // ========================================================

            if (donnees.ValueKind == JsonValueKind.Undefined ||
                donnees.ValueKind == JsonValueKind.Null)
            {
                _logger.LogWarning(
                    "Export PDF avec données nulles. " +
                    "Type={TypeRapport}, Société={SocieteId}",
                    typeNormalise,
                    societeId.Value);

                return BadRequest(new
                {
                    message =
                        "Aucune donnée de rapport n'a été reçue."
                });
            }

            if (donnees.ValueKind == JsonValueKind.Object &&
                !donnees.EnumerateObject().Any())
            {
                _logger.LogWarning(
                    "Export PDF avec objet JSON vide. " +
                    "Type={TypeRapport}, Société={SocieteId}",
                    typeNormalise,
                    societeId.Value);

                return BadRequest(new
                {
                    message =
                        "Les données du rapport sont vides."
                });
            }

            if (donnees.ValueKind == JsonValueKind.Array &&
                !donnees.EnumerateArray().Any())
            {
                _logger.LogWarning(
                    "Export PDF avec tableau JSON vide. " +
                    "Type={TypeRapport}, Société={SocieteId}",
                    typeNormalise,
                    societeId.Value);

                return BadRequest(new
                {
                    message =
                        "Le rapport ne contient aucune donnée."
                });
            }

            // ========================================================
            // 5. LOG DES DONNÉES
            // ========================================================

            var jsonRecu =
                donnees.GetRawText();

            _logger.LogInformation(
                "EXPORT PDF - Type={TypeRapport}, " +
                "Titre={TitreRapport}, Société={SocieteId}, " +
                "JsonLength={JsonLength}",
                typeNormalise,
                titre,
                societeId.Value,
                jsonRecu.Length);

            _logger.LogDebug(
                "EXPORT PDF - Données reçues : {Donnees}",
                jsonRecu);

            // ========================================================
            // 6. GÉNÉRATION DU PDF
            // ========================================================

            // ========================================================
            // 6. GÉNÉRATION DU PDF
            // ========================================================

            byte[] pdfBytes;

            if (typeNormalise == "occupation-vacance")
            {
                var rapport =
                    JsonSerializer.Deserialize<RapportOccupationVacanceDto>(
                        donnees.GetRawText(),
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (rapport == null)
                {
                    return BadRequest(new
                    {
                        message =
                            "Impossible de convertir les données du rapport d'occupation et de vacance."
                    });
                }

                pdfBytes =
                    _rapportPdfService.GenererRapportOccupationVacancePdf(
                        rapport);
            }
            else
            {
                // Les autres rapports conservent leur génération actuelle.
                pdfBytes =
                    _rapportPdfService.GenererRapportPdf(
                        typeNormalise,
                        titre,
                        donnees);
            }

            // ========================================================
            // 7. VALIDATION DU PDF
            // ========================================================

            if (pdfBytes == null ||
                pdfBytes.Length == 0)
            {
                _logger.LogError(
                    "Le service PDF a retourné un fichier vide. " +
                    "Type={TypeRapport}, Société={SocieteId}",
                    typeNormalise,
                    societeId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "Le service de génération PDF " +
                            "n'a produit aucune donnée."
                    });
            }

            _logger.LogInformation(
                "PDF généré avec succès. " +
                "Type={TypeRapport}, Taille={Taille} octets",
                typeNormalise,
                pdfBytes.Length);

            // ========================================================
            // 8. NOM DU FICHIER
            // ========================================================

            var nomFichier =
                $"Rapport_{typeNormalise}_" +
                $"{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            // ========================================================
            // 9. RETOUR
            // ========================================================

            return File(
                pdfBytes,
                "application/pdf",
                nomFichier);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la génération du PDF. " +
                "Type={TypeRapport}",
                request?.TypeRapport);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message =
                        "Erreur lors de la génération du PDF.",

                    detail =
                        ex.InnerException?.Message
                        ?? ex.Message
                });
        }
    }


    [HttpGet("encaissement-recouvrement")]
    public async Task<IActionResult> ObtenirRapportEncaissementRecouvrement(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        try
        {
            if (dateDebut == default || dateFin == default)
            {
                return BadRequest(new
                {
                    message = "Les dates de début et de fin sont obligatoires."
                });
            }

            if (dateDebut.Date > dateFin.Date)
            {
                return BadRequest(new
                {
                    message = "La date de début doit être antérieure ou égale à la date de fin."
                });
            }

            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            var rapport =
                await _rapportEncaissementRecouvrementService
                    .GenererRapportAsync(
                        societeId.Value,
                        dateDebut,
                        dateFin,
                        cancellationToken);

            return Ok(rapport);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la récupération du rapport d'encaissement et de recouvrement.");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "Une erreur est survenue lors de la génération du rapport."
                });
        }
    }


    // ============================================================
    // PDF - RAPPORT D'ENCAISSEMENT ET DE RECOUVREMENT
    // ============================================================

    [HttpGet("encaissement-recouvrement/pdf")]
    public async Task<IActionResult> TelechargerRapportEncaissementRecouvrementPdf(
        [FromQuery] DateTime dateDebut,
        [FromQuery] DateTime dateFin,
        CancellationToken cancellationToken)
    {
        try
        {
            // ========================================================
            // 1. VALIDATION DES DATES
            // ========================================================

            if (dateDebut == default || dateFin == default)
            {
                return BadRequest(new
                {
                    message =
                        "Les dates de début et de fin sont obligatoires."
                });
            }

            if (dateDebut.Date > dateFin.Date)
            {
                return BadRequest(new
                {
                    message =
                        "La date de début doit être antérieure ou égale à la date de fin."
                });
            }

            // ========================================================
            // 2. RÉCUPÉRATION DE LA SOCIÉTÉ
            // ========================================================

            var societeId =
                await GetSocieteIdUtilisateurConnecteAsync();

            if (!societeId.HasValue)
            {
                return Forbid();
            }

            // ========================================================
            // 3. GÉNÉRATION DES DONNÉES DU RAPPORT
            // ========================================================

            var rapport =
                await _rapportEncaissementRecouvrementService
                    .GenererRapportAsync(
                        societeId.Value,
                        dateDebut,
                        dateFin,
                        cancellationToken);

            if (rapport == null)
            {
                return NotFound(new
                {
                    message =
                        "Aucune donnée disponible pour générer ce rapport."
                });
            }

            // ========================================================
            // 4. GÉNÉRATION DU DOCUMENT PDF
            // ========================================================

            var pdfBytes =
                _rapportPdfService
                    .GenererRapportEncaissementRecouvrementPdf(
                        rapport);

            if (pdfBytes == null || pdfBytes.Length == 0)
            {
                _logger.LogError(
                    "Le générateur PDF a retourné un fichier vide. " +
                    "Société={SocieteId}",
                    societeId.Value);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message =
                            "La génération du fichier PDF a échoué."
                    });
            }

            // ========================================================
            // 5. NOM DU FICHIER
            // ========================================================

            var nomFichier =
                $"Rapport_Encaissement_Recouvrement_" +
                $"{dateDebut:yyyyMMdd}_{dateFin:yyyyMMdd}.pdf";

            // ========================================================
            // 6. RETOUR DU FICHIER
            // ========================================================

            return File(
                pdfBytes,
                "application/pdf",
                nomFichier);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erreur lors de la génération du PDF " +
                "d'encaissement et de recouvrement. " +
                "DateDebut={DateDebut}, DateFin={DateFin}",
                dateDebut,
                dateFin);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message =
                        "Impossible de générer le PDF du rapport d'encaissement et de recouvrement.",

                    detail =
                        ex.InnerException?.Message ?? ex.Message
                });
        }
    }

    // ============================================================
    // MÉTHODES PRIVÉES
    // ============================================================

    /// <summary>
    /// Récupère l'identifiant de l'utilisateur connecté.
    /// Plusieurs noms de claims sont supportés pour rester
    /// compatible avec les différents JWT/configurations.
    /// </summary>

    // ============================================================
    // CLASSIFICATION DES CHARGES EN 7 CATÉGORIES
    // ============================================================

    private static string ObtenirCategorieCharge(
        TypeCharge typeCharge)
    {
        return typeCharge switch
        {
            // 1. Entretien et travaux

            TypeCharge.Entretien
            or TypeCharge.Reparation
            or TypeCharge.TravauxAmelioration
                => "Entretien et travaux",

            // 2. Eau et services

            TypeCharge.Eau
            or TypeCharge.Electricite
            or TypeCharge.Assainissement
            or TypeCharge.Dechets
                => "Eau et services",

            // 3. Fiscalité immobilière

            TypeCharge.TaxeFonciere
                => "Fiscalité immobilière",

            // 4. Assurance et gestion

            TypeCharge.Assurance
            or TypeCharge.FraisGestion
            or TypeCharge.Gardiennage
            or TypeCharge.Nettoyage
                => "Assurance et gestion",

            // 5. Frais financiers

            TypeCharge.InteretEmprunt
            or TypeCharge.FraisBancaires
                => "Frais financiers",

            // 6. Frais professionnels et administratifs

            TypeCharge.HonorairesProfessionnels
            or TypeCharge.FraisNotaire
            or TypeCharge.FraisEnregistrement
            or TypeCharge.FraisPublicite
                => "Frais professionnels et administratifs",

            // 7. Autres dépenses

            TypeCharge.ChargesCopropriete
            or TypeCharge.TransportMateriaux
            or TypeCharge.Autre
                => "Autres dépenses",

            _ => "Autres dépenses"
        };
    }

    private Guid? GetCurrentUserId()
    {
        var value =
            User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("Id")?.Value;

        return Guid.TryParse(
            value,
            out var utilisateurId)
            ? utilisateurId
            : null;
    }

    /// <summary>
    /// Retourne la société de l'utilisateur actuellement connecté.
    /// Tous les rapports sont cloisonnés par cette société.
    /// </summary>
    private async Task<Guid?>
        GetSocieteIdUtilisateurConnecteAsync()
    {
        var utilisateurId =
            GetCurrentUserId();

        if (!utilisateurId.HasValue)
        {
            return null;
        }

        var utilisateur =
            await _context.Utilisateurs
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

    /// <summary>
    /// Construit la liste des impayés du mois courant.
    /// Un paiement partiel laisse apparaître le solde restant.
    /// Les paiements supprimés sont exclus.
    /// </summary>
    private List<ImpayeRapportDto>
        ConstruireImpayes(
            IEnumerable<MarionGI.Domain.Entities.Contrat> contrats,
            DateTime debutMois,
            DateTime debutMoisSuivant,
            DateTime maintenant)
    {
        var result =
            new List<ImpayeRapportDto>();

        foreach (var contrat in contrats)
        {
            var dateLimite =
                debutMois.AddDays(
                    contrat.DelaiJoursTolerance);

            if (maintenant <= dateLimite)
            {
                continue;
            }

            var montantPaye =
                contrat.Paiements?
                    .Where(p =>
                        !p.EstSupprime &&
                        p.StatutTransaction ==
                            StatutTransaction.Confirme &&
                        p.DatePaiement >= debutMois &&
                        p.DatePaiement < debutMoisSuivant)
                    .Sum(p => p.Montant)
                ?? 0m;

            var montantLoyer =
                contrat.MontantLoyer;

            var solde =
                montantLoyer - montantPaye;

            if (solde <= 0)
            {
                continue;
            }

            var joursRetard =
                (maintenant.Date -
                 dateLimite.Date).Days;

            var uniteReference =
                contrat.UniteLocative?.Reference
                ?? TextesMessages.NonApplique;

            var bienNom =
                contrat.UniteLocative?
                    .BienImmobilier?
                    .Nom
                ?? TextesMessages.NonApplique;

            var bienReference =
                contrat.UniteLocative?
                    .BienImmobilier?
                    .Reference
                ?? TextesMessages.NonApplique;

            var locataireNom =
                contrat.Locataire == null
                    ? TextesMessages.NonApplique
                    : $"{contrat.Locataire.Prenom} " +
                      $"{contrat.Locataire.Nom}";

            var locataireTelephone =
                contrat.Locataire?.Telephone
                ?? TextesMessages.NonApplique;

            result.Add(
                new ImpayeRapportDto
                {
                    ContratId =
                        contrat.Id,

                    UniteReference =
                        uniteReference,

                    BienNom =
                        bienNom,

                    BienReference =
                        bienReference,

                    LocataireNom =
                        locataireNom,

                    LocataireTelephone =
                        locataireTelephone,

                    MontantLoyer =
                        montantLoyer,

                    MontantPaye =
                        montantPaye,

                    Solde =
                        solde,

                    DelaiToleranceJours =
                        contrat.DelaiJoursTolerance,

                    DateLimite =
                        dateLimite,

                    JoursDeRetard =
                        joursRetard
                });
        }

        return result;
    }

    // ============================================================
    // DTO INTERNE
    // ============================================================

    private sealed class ImpayeRapportDto
    {
        public Guid ContratId { get; set; }

        public string UniteReference { get; set; }
            = TextesMessages.NonApplique;

        public string BienNom { get; set; }
            = TextesMessages.NonApplique;

        public string BienReference { get; set; }
            = TextesMessages.NonApplique;

        public string LocataireNom { get; set; }
            = TextesMessages.NonApplique;

        public string LocataireTelephone { get; set; }
            = TextesMessages.NonApplique;

        public decimal MontantLoyer { get; set; }

        public decimal MontantPaye { get; set; }

        public decimal Solde { get; set; }

        public int DelaiToleranceJours { get; set; }

        public DateTime DateLimite { get; set; }

        public int JoursDeRetard { get; set; }
    }
}
