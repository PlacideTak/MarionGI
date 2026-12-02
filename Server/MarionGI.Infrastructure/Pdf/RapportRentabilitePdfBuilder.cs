
using MarionGI.Application.Dtos.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportRentabilitePdfBuilder
{
    private static readonly CultureInfo Culture =
        CultureInfo.GetCultureInfo("fr-FR");

    public static byte[] Generer(RapportRentabiliteDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.PageColor(Colors.White);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Arial").FontSize(9));

                // EN-TÊTE
                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item()
                                .Text("MarionGI")
                                .Bold()
                                .FontSize(18)
                                .FontColor("#1F6F54");

                            col.Item()
                                .Text("Gestion immobilière")
                                .FontSize(8)
                                .FontColor(Colors.Grey.Darken1);
                        });

                        row.RelativeItem().AlignRight().Column(col =>
                        {
                            col.Item()
                                .Text("RAPPORT DE RENTABILITÉ")
                                .Bold()
                                .FontSize(12)
                                .FontColor("#1F6F54");

                            col.Item()
                                .Text(
                                    $"Période : {rapport.DateDebut:dd/MM/yyyy} " +
                                    $"au {rapport.DateFin:dd/MM/yyyy}")
                                .FontSize(9);
                        });
                    });

                    header.Item()
                        .PaddingTop(8)
                        .LineHorizontal(1)
                        .LineColor("#1F6F54");
                });

                // CONTENU
                page.Content()
                    .PaddingVertical(15)
                    .Column(col =>
                    {
                        col.Spacing(12);

                        // INTRODUCTION
                        col.Item()
                            .Text("Synthèse financière")
                            .Bold()
                            .FontSize(14)
                            .FontColor("#1F6F54");

                        // SYNTHÈSE
                        col.Item().Border(1)
                            .BorderColor("#D9E5DF")
                            .Padding(10)
                            .Column(synthese =>
                            {
                                synthese.Spacing(6);

                                AfficherIndicateur(
                                    synthese,
                                    "Nombre de biens",
                                    rapport.Synthese.NombreBiens.ToString(Culture));

                                AfficherIndicateur(
                                    synthese,
                                    "Loyers encaissés",
                                    F(rapport.Synthese.TotalLoyersEncaisse));

                                AfficherIndicateur(
                                    synthese,
                                    "Charges locatives encaissées",
                                    F(rapport.Synthese.TotalChargesLocativesEncaisse));

                                AfficherIndicateur(
                                    synthese,
                                    "Cautions encaissées",
                                    F(rapport.Synthese.TotalCautionsEncaisse));

                                AfficherIndicateur(
                                    synthese,
                                    "Autres encaissements",
                                    F(rapport.Synthese.TotalAutresEncaissements));

                                AfficherIndicateur(
                                    synthese,
                                    "Dépenses engagées",
                                    F(rapport.Synthese.TotalDepensesEngagees));

                                AfficherIndicateur(
                                    synthese,
                                    "Dépenses payées",
                                    F(rapport.Synthese.TotalDepensesPayees));

                                AfficherIndicateur(
                                    synthese,
                                    "Frais de transaction",
                                    F(rapport.Synthese.TotalFraisTransaction));

                                synthese.Item()
                                    .PaddingTop(5)
                                    .LineHorizontal(1)
                                    .LineColor("#1F6F54");

                                // RÉSULTAT OPÉRATIONNEL DE TRÉSORERIE
                                AfficherIndicateur(
                                    synthese,
                                    "Résultat opérationnel de trésorerie",
                                    F(rapport.Synthese.ResultatOperationnelTresorerie),
                                    true);

                                // RÉSULTAT OPÉRATIONNEL ENGAGÉ
                                AfficherIndicateur(
                                    synthese,
                                    "Résultat opérationnel engagé",
                                    F(rapport.Synthese.ResultatOperationnelEngage),
                                    true);
                            });

                        // OCCUPATION
                        col.Item()
                            .Text("Indicateurs d'occupation")
                            .Bold()
                            .FontSize(12)
                            .FontColor("#1F6F54");

                        col.Item().Border(1)
                            .BorderColor("#D9E5DF")
                            .Padding(10)
                            .Column(occupation =>
                            {
                                occupation.Spacing(5);

                                AfficherIndicateur(
                                    occupation,
                                    "Nombre total d'unités",
                                    rapport.Synthese.NombreUnites.ToString(Culture));

                                AfficherIndicateur(
                                    occupation,
                                    "Unités occupées",
                                    rapport.Synthese.NombreUnitesOccupees.ToString(Culture));

                                AfficherIndicateur(
                                    occupation,
                                    "Unités disponibles",
                                    rapport.Synthese.NombreUnitesDisponibles.ToString(Culture));

                                AfficherIndicateur(
                                    occupation,
                                    "Unités en travaux",
                                    rapport.Synthese.NombreUnitesEnTravaux.ToString(Culture));

                                AfficherIndicateur(
                                    occupation,
                                    "Taux d'occupation",
                                    $"{rapport.Synthese.TauxOccupation:N2} %");
                            });

                        // DÉTAIL PAR BIEN
                        col.Item()
                            .PaddingTop(5)
                            .Text("Détail par bien immobilier")
                            .Bold()
                            .FontSize(14)
                            .FontColor("#1F6F54");

                        if (rapport.Biens.Count == 0)
                        {
                            col.Item()
                                .Text("Aucun bien immobilier trouvé pour cette société.")
                                .Italic()
                                .FontColor(Colors.Grey.Darken1);
                        }

                        foreach (var bien in rapport.Biens.OrderBy(b => b.Nom))
                        {
                            col.Item()
                                .Border(1)
                                .BorderColor("#D9E5DF")
                                .Padding(10)
                                .Column(detail =>
                                {
                                    detail.Spacing(6);

                                    detail.Item()
                                        .Text($"{bien.Nom} — {bien.Reference}")
                                        .Bold()
                                        .FontSize(11)
                                        .FontColor("#1F6F54");

                                    detail.Item()
                                        .Text($"{bien.Ville} — {bien.Quartier}")
                                        .FontSize(8)
                                        .FontColor(Colors.Grey.Darken1);

                                    AfficherIndicateur(
                                        detail,
                                        "Loyers encaissés",
                                        F(bien.TotalLoyersEncaisse));

                                    AfficherIndicateur(
                                        detail,
                                        "Charges locatives encaissées",
                                        F(bien.TotalChargesLocativesEncaisse));

                                    AfficherIndicateur(
                                        detail,
                                        "Cautions encaissées",
                                        F(bien.TotalCautionsEncaisse));

                                    AfficherIndicateur(
                                        detail,
                                        "Autres encaissements",
                                        F(bien.TotalAutresEncaissements));

                                    AfficherIndicateur(
                                        detail,
                                        "Dépenses engagées",
                                        F(bien.TotalDepensesEngagees));

                                    AfficherIndicateur(
                                        detail,
                                        "Dépenses payées",
                                        F(bien.TotalDepensesPayees));

                                    AfficherIndicateur(
                                        detail,
                                        "Frais de transaction",
                                        F(bien.TotalFraisTransaction));

                                    detail.Item()
                                        .PaddingTop(4)
                                        .LineHorizontal(1)
                                        .LineColor("#1F6F54");

                                    // DEUX RÉSULTATS OPÉRATIONNELS
                                    AfficherIndicateur(
                                        detail,
                                        "Résultat opérationnel de trésorerie",
                                        F(bien.ResultatOperationnelTresorerie),
                                        true);

                                    AfficherIndicateur(
                                        detail,
                                        "Résultat opérationnel engagé",
                                        F(bien.ResultatOperationnelEngage),
                                        true);

                                    // VALEURS IMMOBILIÈRES
                                    AfficherIndicateur(
                                        detail,
                                        "Valeur d'acquisition",
                                        F(bien.ValeurAcquisition));

                                    AfficherIndicateur(
                                        detail,
                                        "Valeur estimée",
                                        F(bien.ValeurEstimee));

                                    // RENDEMENTS
                                    AfficherIndicateur(
                                        detail,
                                        "Rendement sur acquisition",
                                        Pourcentage(bien.RendementSurAcquisition));

                                    AfficherIndicateur(
                                        detail,
                                        "Rendement sur valeur estimée",
                                        Pourcentage(bien.RendementSurValeurEstimee));

                                    detail.Item()
                                        .Text(
                                            "Les rendements sont calculés sur le résultat opérationnel de trésorerie.")
                                        .Italic()
                                        .FontSize(7)
                                        .FontColor(Colors.Grey.Darken1);

                                    // OCCUPATION DU BIEN
                                    detail.Item()
                                        .PaddingTop(4)
                                        .Text("Occupation du bien")
                                        .Bold()
                                        .FontColor("#1F6F54");

                                    AfficherIndicateur(
                                        detail,
                                        "Unités occupées / total",
                                        $"{bien.NombreUnitesOccupees} / {bien.NombreUnites}");

                                    AfficherIndicateur(
                                        detail,
                                        "Unités disponibles",
                                        bien.NombreUnitesDisponibles.ToString(Culture));

                                    AfficherIndicateur(
                                        detail,
                                        "Unités en travaux",
                                        bien.NombreUnitesEnTravaux.ToString(Culture));

                                    AfficherIndicateur(
                                        detail,
                                        "Taux d'occupation",
                                        $"{bien.TauxOccupation:N2} %");

                                    // VENTILATION DES CHARGES
                                    detail.Item()
                                        .PaddingTop(8)
                                        .Text("Ventilation des dépenses")
                                        .Bold()
                                        .FontColor("#1F6F54");

                                    if (bien.VentilationCharges.Count == 0)
                                    {
                                        detail.Item()
                                            .Text("Aucune dépense enregistrée sur la période.")
                                            .Italic()
                                            .FontColor(Colors.Grey.Darken1);
                                    }
                                    else
                                    {
                                        detail.Item().Table(table =>
                                        {
                                            table.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(2);
                                                columns.RelativeColumn(1);
                                            });

                                            table.Header(header =>
                                            {
                                                header.Cell()
                                                    .Element(HeaderCellStyle)
                                                    .Text("Catégorie");

                                                header.Cell()
                                                    .Element(HeaderCellStyle)
                                                    .Text("Engagé");

                                                header.Cell()
                                                    .Element(HeaderCellStyle)
                                                    .Text("Payé");

                                                header.Cell()
                                                    .Element(HeaderCellStyle)
                                                    .AlignRight()
                                                    .Text("Nombre");
                                            });

                                            foreach (var charge in bien.VentilationCharges)
                                            {
                                                table.Cell()
                                                    .Element(DataCellStyle)
                                                    .Text(charge.TypeCharge.ToString());

                                                table.Cell()
                                                    .Element(DataCellStyle)
                                                    .Text(F(charge.MontantEngage));

                                                table.Cell()
                                                    .Element(DataCellStyle)
                                                    .Text(F(charge.MontantPaye));

                                                table.Cell()
                                                    .Element(DataCellStyle)
                                                    .AlignRight()
                                                    .Text(charge.NombreDepenses.ToString(Culture));
                                            }
                                        });
                                    }
                                });
                        }

                        // NOTE MÉTHODOLOGIQUE
                        col.Item()
                            .PaddingTop(8)
                            .Background("#F2F6F4")
                            .Padding(8)
                            .Column(note =>
                            {
                                note.Item()
                                    .Text("Note méthodologique")
                                    .Bold()
                                    .FontColor("#1F6F54");

                                note.Item()
                                    .Text(
                                        "Les revenus d'exploitation comprennent les loyers " +
                                        "encaissés, les charges locatives encaissées et les " +
                                        "autres encaissements. Les cautions sont présentées " +
                                        "séparément et exclues des deux résultats opérationnels, " +
                                        "car elles constituent des sommes potentiellement " +
                                        "remboursables au locataire.")
                                    .FontSize(8);

                                note.Item()
                                    .PaddingTop(4)
                                    .Text(
                                        "Le résultat opérationnel de trésorerie correspond " +
                                        "aux revenus d'exploitation encaissés diminués des " +
                                        "dépenses effectivement payées et des frais de transaction.")
                                    .FontSize(8);

                                note.Item()
                                    .PaddingTop(4)
                                    .Text(
                                        "Le résultat opérationnel engagé correspond aux " +
                                        "mêmes revenus encaissés diminués des dépenses engagées " +
                                        "pendant la période et des frais de transaction.")
                                    .FontSize(8);

                                note.Item()
                                    .PaddingTop(4)
                                    .Text(
                                        "Les rendements immobiliers sont calculés sur le résultat " +
                                        "opérationnel de trésorerie. Ces indicateurs ne constituent " +
                                        "ni un calcul de l'impôt ni un résultat fiscal.")
                                    .FontSize(8);
                            });
                    });

                // PIED DE PAGE
                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Rapport généré le ");

                        text.Span(DateTime.Now.ToString(
                                "dd/MM/yyyy HH:mm",
                                Culture))
                            .Bold();

                        text.Span(" — Page ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
        });

        return document.GeneratePdf();
    }

    // =========================================================
    // AFFICHAGE D'UN INDICATEUR
    // =========================================================

    private static void AfficherIndicateur(
        ColumnDescriptor column,
        string libelle,
        string valeur,
        bool important = false)
    {
        column.Item().Row(row =>
        {
            var libelleText = row.RelativeItem()
                .Text(libelle)
                .FontSize(9);

            var valeurText = row.RelativeItem()
                .AlignRight()
                .Text(valeur)
                .FontSize(9);

            if (important)
            {
                libelleText.Bold();

                valeurText
                    .Bold()
                    .FontColor("#1F6F54");
            }
        });
    }

    // =========================================================
    // STYLE EN-TÊTE TABLEAU
    // =========================================================

    private static IContainer HeaderCellStyle(IContainer container)
    {
        return container
            .Background("#E8F3EE")
            .Border(1)
            .BorderColor("#B8CEC4")
            .Padding(5)
            .DefaultTextStyle(style =>
                style.Bold().FontSize(8));
    }

    // =========================================================
    // STYLE CELLULE TABLEAU
    // =========================================================

    private static IContainer DataCellStyle(IContainer container)
    {
        return container
            .Border(1)
            .BorderColor("#D9D9D9")
            .Padding(5)
            .DefaultTextStyle(style =>
                style.FontSize(7));
    }

    // =========================================================
    // FORMATAGE MONTANT
    // =========================================================

    private static string F(decimal montant)
    {
        return montant.ToString("N0", Culture) + " FCFA";
    }

    private static string F(decimal? montant)
    {
        return montant.HasValue
            ? F(montant.Value)
            : "Non renseignée";
    }

    // =========================================================
    // FORMATAGE POURCENTAGE
    // =========================================================

    private static string Pourcentage(decimal? valeur)
    {
        return valeur.HasValue
            ? $"{valeur.Value:N2} %"
            : "Non calculable";
    }
}
