using System.Globalization;
using System.Net;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using MarionGI.Infrastructure.Pdf;
using MarionGI.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace MarionGI.Api.PaiementProvider;

public class NotificationEmailBackgroundService : BackgroundService
{
    private const int NombreTentativesMax = 8;

    private static readonly TimeSpan IntervalleVerification =
        TimeSpan.FromSeconds(10);

    // Une notification EnCours est récupérée après 30 minutes
    // si le processus qui la traitait s'est interrompu.
    private static readonly TimeSpan DelaiRecuperation =
        TimeSpan.FromMinutes(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationEmailBackgroundService> _logger;

    public NotificationEmailBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationEmailBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Le service de traitement des notifications email démarre.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var notificationTraitee =
                    await TraiterProchaineNotificationAsync(stoppingToken);

                if (!notificationTraitee)
                {
                    await Task.Delay(
                        IntervalleVerification,
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erreur lors du traitement des notifications email.");

                await Task.Delay(
                    IntervalleVerification,
                    stoppingToken);
            }
        }

        _logger.LogInformation(
            "Le service de traitement des notifications email s'arrête.");
    }

    private async Task<bool> TraiterProchaineNotificationAsync(
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<MarionDbContext>();

        var maintenant = DateTime.UtcNow;
        var dateLimiteRecuperation = maintenant - DelaiRecuperation;

        // Recherche d'une notification en attente ou abandonnée
        // par un précédent processus.
        var notificationId = await context.NotificationsEmails
            .AsNoTracking()
            .Where(n =>
                (
                    n.Statut == StatutNotificationEmail.EnAttente &&
                    n.DateProchaineTentative <= maintenant
                )
                ||
                (
                    n.Statut == StatutNotificationEmail.EnCours &&
                    n.DatePriseEnCharge != null &&
                    n.DatePriseEnCharge < dateLimiteRecuperation
                ))
            .OrderBy(n => n.DateProchaineTentative)
            .Select(n => (Guid?)n.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (notificationId == null)
        {
            return false;
        }

        // Réservation atomique : une seule instance peut
        // prendre en charge cette notification à cet instant.
        var nombreLignesModifiees = await context.NotificationsEmails
            .Where(n =>
                n.Id == notificationId.Value &&
                (
                    (
                        n.Statut == StatutNotificationEmail.EnAttente &&
                        n.DateProchaineTentative <= maintenant
                    )
                    ||
                    (
                        n.Statut == StatutNotificationEmail.EnCours &&
                        n.DatePriseEnCharge != null &&
                        n.DatePriseEnCharge < dateLimiteRecuperation
                    )
                ))
            .ExecuteUpdateAsync(update => update
                .SetProperty(
                    n => n.Statut,
                    StatutNotificationEmail.EnCours)
                .SetProperty(
                    n => n.DatePriseEnCharge,
                    (DateTime?)maintenant)
                .SetProperty(
                    n => n.DateDerniereTentative,
                    (DateTime?)maintenant)
                .SetProperty(
                    n => n.NombreTentatives,
                    n => n.NombreTentatives + 1),
                cancellationToken);

        if (nombreLignesModifiees == 0)
        {
            return false;
        }

        var notification = await context.NotificationsEmails
            .Include(n => n.Paiement)
                .ThenInclude(p => p.Contrat)
                    .ThenInclude(c => c.Locataire)
            .Include(n => n.Paiement)
                .ThenInclude(p => p.Contrat)
                    .ThenInclude(c => c.UniteLocative)
            .FirstOrDefaultAsync(
                n => n.Id == notificationId.Value,
                cancellationToken);

        if (notification == null)
        {
            _logger.LogWarning(
                "La notification email {NotificationId} est introuvable.",
                notificationId.Value);

            return true;
        }

        // Une notification récupérée après 8 tentatives
        // ne doit pas provoquer une neuvième tentative.
        if (notification.NombreTentatives > NombreTentativesMax)
        {
            notification.Statut =
                StatutNotificationEmail.EchecDefinitif;

            notification.DerniereErreur =
                "Le nombre maximal de tentatives d'envoi a été atteint.";

            notification.DatePriseEnCharge = null;

            await context.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "La notification email {NotificationId} a atteint " +
                "le nombre maximal de tentatives.",
                notification.Id);

            return true;
        }

        if (string.IsNullOrWhiteSpace(notification.EmailDestinataire))
        {
            notification.Statut =
                StatutNotificationEmail.EchecDefinitif;

            notification.DerniereErreur =
                "Aucune adresse email de destination n'est renseignée.";

            notification.DatePriseEnCharge = null;

            await context.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "La notification email {NotificationId} ne possède " +
                "pas d'adresse de destination.",
                notification.Id);

            return true;
        }

        var paiement = notification.Paiement;

        // Protection supplémentaire : ne jamais envoyer une quittance
        // pour une transaction qui n'est pas confirmée.
        if (paiement.StatutTransaction != StatutTransaction.Confirme)
        {
            notification.Statut =
                StatutNotificationEmail.EchecDefinitif;

            notification.DerniereErreur =
                "Le paiement associé à cette notification n'est pas confirmé.";

            notification.DatePriseEnCharge = null;

            await context.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "Envoi annulé : le paiement {PaiementId} n'est pas confirmé.",
                paiement.Id);

            return true;
        }

        try
        {
            var pdfService = scope.ServiceProvider
                .GetRequiredService<IQuittancePdfService>();

            var emailService = scope.ServiceProvider
                .GetRequiredService<IEmailService>();

            var quittancePdf =
                pdfService.GenererQuittance(paiement);

            var nomFichier =
                $"Quittance-{paiement.Id:N}.pdf";

            var contenuHtml = ConstruireContenuHtml(
                notification,
                paiement);

            await emailService.EnvoyerCourrielAvecPieceJointeAsync(
                notification.EmailDestinataire,
                notification.NomDestinataire,
                notification.Sujet,
                contenuHtml,
                nomFichier,
                quittancePdf,
                cancellationToken);

            notification.Statut =
                StatutNotificationEmail.Envoyee;

            notification.DateEnvoi = DateTime.UtcNow;
            notification.DatePriseEnCharge = null;
            notification.DerniereErreur = null;

            await context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Courriel de confirmation envoyé pour le paiement {PaiementId}.",
                paiement.Id);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // La notification restera EnCours.
            // Elle pourra être récupérée après le délai de réservation.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Échec de l'envoi du courriel pour le paiement {PaiementId}.",
                paiement.Id);

            await EnregistrerEchecAsync(
                context,
                notification,
                ex,
                cancellationToken);
        }

        return true;
    }

    private async Task EnregistrerEchecAsync(
        MarionDbContext context,
        NotificationEmail notification,
        Exception exception,
        CancellationToken cancellationToken)
    {
        notification.DerniereErreur =
            exception.Message.Length > 2000
                ? exception.Message[..2000]
                : exception.Message;

        notification.DatePriseEnCharge = null;

        if (notification.NombreTentatives >= NombreTentativesMax)
        {
            notification.Statut =
                StatutNotificationEmail.EchecDefinitif;

            _logger.LogError(
                "La notification email {NotificationId} a échoué " +
                "après {NombreTentatives} tentatives.",
                notification.Id,
                notification.NombreTentatives);
        }
        else
        {
            notification.Statut =
                StatutNotificationEmail.EnAttente;

            notification.DateProchaineTentative =
                DateTime.UtcNow +
                ObtenirDelaiNouvelleTentative(
                    notification.NombreTentatives);

            _logger.LogWarning(
                "Nouvelle tentative prévue pour la notification " +
                "{NotificationId} à {DateProchaineTentative}.",
                notification.Id,
                notification.DateProchaineTentative);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static TimeSpan ObtenirDelaiNouvelleTentative(
        int nombreTentatives)
    {
        return nombreTentatives switch
        {
            1 => TimeSpan.FromMinutes(1),
            2 => TimeSpan.FromMinutes(5),
            3 => TimeSpan.FromMinutes(15),
            4 => TimeSpan.FromHours(1),
            5 => TimeSpan.FromHours(3),
            6 => TimeSpan.FromHours(6),
            _ => TimeSpan.FromHours(12)
        };
    }

    private static string ConstruireContenuHtml(
        NotificationEmail notification,
        Paiement paiement)
    {
        var nom = WebUtility.HtmlEncode(
            notification.NomDestinataire);

        var numeroQuittance = WebUtility.HtmlEncode(
            paiement.NumeroQuittance);

        var referenceTransaction = WebUtility.HtmlEncode(
            paiement.ReferenceTransactionOperateur
            ?? "Non renseignée");

        var montant = paiement.Montant.ToString(
            "N0",
            CultureInfo.GetCultureInfo("fr-FR"));

        var datePaiement = (
            paiement.DateConfirmation ?? paiement.DatePaiement
        ).ToString(
            "dd/MM/yyyy à HH:mm",
            CultureInfo.GetCultureInfo("fr-FR"));

        var modePaiement = WebUtility.HtmlEncode(
            paiement.ModePaiement.ToString());

        return $"""
            <!DOCTYPE html>
            <html lang="fr">
            <head>
                <meta charset="UTF-8">
                <title>Confirmation de paiement MarionGI</title>
            </head>
            <body style="font-family: Arial, sans-serif; color: #333;">
                <h2>Confirmation de votre paiement</h2>

                <p>Bonjour {nom},</p>

                <p>
                    Nous vous confirmons que votre paiement a bien été
                    enregistré dans MarionGI.
                </p>

                <h3>Détails de la transaction</h3>

                <table cellpadding="8" cellspacing="0"
                       style="border-collapse: collapse;">
                    <tr>
                        <td><strong>Numéro de quittance</strong></td>
                        <td>{numeroQuittance}</td>
                    </tr>
                    <tr>
                        <td><strong>Montant payé</strong></td>
                        <td>{montant} FCFA</td>
                    </tr>
                    <tr>
                        <td><strong>Date du paiement</strong></td>
                        <td>{datePaiement}</td>
                    </tr>
                    <tr>
                        <td><strong>Mode de paiement</strong></td>
                        <td>{modePaiement}</td>
                    </tr>
                    <tr>
                        <td><strong>Référence opérateur</strong></td>
                        <td>{referenceTransaction}</td>
                    </tr>
                </table>

                <p>
                    Votre quittance est jointe à ce courriel au format PDF.
                    Nous vous remercions d'avoir utilisé MarionGI.
                </p>

                <p>
                    Cordialement,<br>
                    L'équipe MarionGI
                </p>
            </body>
            </html>
            """;
    }
}
