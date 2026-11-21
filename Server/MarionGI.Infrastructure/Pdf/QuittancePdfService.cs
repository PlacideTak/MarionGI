
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.Json;

namespace MarionGI.Infrastructure.Pdf;

public class QuittancePdfService : IQuittancePdfService
{
    private readonly IWebHostEnvironment _env;

    public QuittancePdfService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public byte[] GenererQuittance(Paiement paiement)
    {
        ArgumentNullException.ThrowIfNull(paiement);

        // ============================================================
        // 1. Charger les paramètres MarionGI
        // ============================================================

        string webRootPath =
            _env.WebRootPath ??
            Path.Combine(_env.ContentRootPath, "wwwroot");

        string filePath = Path.Combine(
            webRootPath,
            "MarionGISettings.json");

        var config = new ParametresDto();

        if (File.Exists(filePath))
        {
            string jsonContent = File.ReadAllText(filePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            config =
                JsonSerializer.Deserialize<ParametresDto>(
                    jsonContent,
                    options)
                ?? new ParametresDto();
        }

        // ============================================================
        // 2. Configuration QuestPDF
        // ============================================================

        QuestPDF.Settings.License = LicenseType.Community;

        // ============================================================
        // 3. Récupération des informations
        // ============================================================

        var contrat = paiement.Contrat;
        var locataire = contrat?.Locataire;
        var uniteLocative = contrat?.UniteLocative;

        string nomLocataire =
            $"{locataire?.Prenom ?? string.Empty} {locataire?.Nom ?? string.Empty}"
            .Trim();

        if (string.IsNullOrWhiteSpace(nomLocataire))
            nomLocataire = "Locataire";

        // Type de l'unité : Appartement, Villa, Studio, etc.
        string typeUnite = uniteLocative != null
            ? uniteLocative.Type.ToString()
            : "Unité locative";

        // Référence propre à l'unité locative
        string referenceUnite =
            string.IsNullOrWhiteSpace(uniteLocative?.Reference)
                ? "N/A"
                : uniteLocative.Reference;

        string modePaiement =
            paiement.ModePaiement.ToString();

        string typePaiement =
            ObtenirLibelleTypePaiement(paiement.TypePaiement);

        string referenceTransaction =
            string.IsNullOrWhiteSpace(
                paiement.ReferenceTransactionOperateur)
                ? "N/A"
                : paiement.ReferenceTransactionOperateur;

        // ============================================================
        // 4. Génération du PDF
        // ============================================================

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5.Landscape());
                page.Margin(20);
                page.PageColor(Colors.White);

                page.DefaultTextStyle(x => x
                    .FontSize(10)
                    .FontFamily("Arial"));

                // ====================================================
                // EN-TÊTE
                // ====================================================

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item()
                                .Text(config.NomSociete ?? "MarionGI")
                                .Bold()
                                .FontSize(18)
                                .FontColor("#1F6F54");

                            if (!string.IsNullOrWhiteSpace(config.Adresse))
                            {
                                col.Item()
                                    .Text(config.Adresse)
                                    .FontSize(8);
                            }

                            if (!string.IsNullOrWhiteSpace(config.Telephone))
                            {
                                col.Item()
                                    .Text(config.Telephone)
                                    .FontSize(8);
                            }

                            if (!string.IsNullOrWhiteSpace(config.Email))
                            {
                                col.Item()
                                    .Text(config.Email)
                                    .FontSize(8);
                            }
                        });

                        row.ConstantItem(150).Column(col =>
                        {
                            col.Item()
                                .AlignRight()
                                .Text("QUITTANCE N°")
                                .Bold();

                            col.Item()
                                .AlignRight()
                                .Text(paiement.NumeroQuittance ?? "N/A")
                                .FontSize(12)
                                .FontColor("#1F6F54")
                                .Bold();
                        });
                    });

                    header.Item()
                        .PaddingTop(8)
                        .LineHorizontal(1)
                        .LineColor("#1F6F54");
                });

                // ====================================================
                // CONTENU
                // ====================================================

                page.Content()
                    .PaddingVertical(12)
                    .Column(col =>
                    {
                        col.Spacing(8);

                        col.Item()
                            .Text("REÇU DE PAIEMENT")
                            .FontSize(15)
                            .Bold()
                            .FontColor("#1F6F54");

                        col.Item()
                            .Text($"Reçu de M./Mme : {nomLocataire}")
                            .Bold();

                        col.Item()
                            .PaddingVertical(4)
                            .Text($"La somme de : {paiement.Montant:N0} FCFA")
                            .FontSize(15)
                            .Bold()
                            .FontColor("#1F6F54");

                        col.Item()
                            .Text($"Nature du paiement : {typePaiement}");

                        col.Item()
                            .Text($"Unité locative : {typeUnite}");

                        col.Item()
                            .Text($"Référence de l'unité : {referenceUnite}");

                        col.Item()
                            .Text($"Mode de règlement : {modePaiement}");

                        col.Item()
                            .Text($"Référence transaction : {referenceTransaction}");

                        col.Item()
                            .Text(
                                $"Date d'encaissement : {paiement.DatePaiement:dd/MM/yyyy HH:mm}");
                    });

                // ====================================================
                // PIED DE PAGE
                // ====================================================

                page.Footer().Row(row =>
                {
                    row.RelativeItem()
                        .Text(config.PiedDePage ?? string.Empty)
                        .FontSize(8)
                        .Italic();

                    row.ConstantItem(100)
                        .AlignRight()
                        .Text("Le Gestionnaire")
                        .Bold();
                });
            });
        });

        // ============================================================
        // 5. Générer le fichier PDF en mémoire
        // ============================================================

        return document.GeneratePdf();
    }

    private static string ObtenirLibelleTypePaiement(TypePaiement? typePaiement)
    {
        return typePaiement switch
        {
            TypePaiement.Loyer => "Loyer",
            TypePaiement.ChargesLocatives => "Charges locatives",
            TypePaiement.Caution => "Caution",
            TypePaiement.Autre => "Autre paiement",
            _ => "Paiement non défini"
        };
    }
}
