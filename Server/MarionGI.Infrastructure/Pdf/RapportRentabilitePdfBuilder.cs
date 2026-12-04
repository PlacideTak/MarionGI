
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

                        // SYNTHÈSE FINANCIÈRE
                        col.Item()
                            .Text("Synthèse financière")
                            .Bold()
                            .FontSize(14)
                            .FontColor("#1F6F54");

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

                                AfficherIndicateur(
                                    synthese,
                                    "Résultat opérationnel de trésorerie",
                                    F(rapport.Synthese.ResultatOperationnelTresorerie),
                                    true);

                                AfficherIndicateur(
                                    synthese,
                                    "Résultat opérationnel engagé",
                                    F(rapport.Synthese.ResultatOperationnelEngage),
                                    true);
                            });

                        // GRAPHIQUE 1 : FLUX FINANCIERS
                        col.Item().Column(graphique =>
                        {
                            AfficherBarresFinancieres(
                                graphique,
                                "1. Visualisation des flux financiers",
                                new List<(string Libelle, decimal Montant)>
                                {
                                    (
                                        "Loyers encaissés",
                                        rapport.Synthese.TotalLoyersEncaisse
                                    ),
                                    (
                                        "Charges locatives encaissées",
                                        rapport.Synthese.TotalChargesLocativesEncaisse
                                    ),
                                    (
                                        "Cautions encaissées",
                                        rapport.Synthese.TotalCautionsEncaisse
                                    ),
                                    (
                                        "Autres encaissements",
                                        rapport.Synthese.TotalAutresEncaissements
                                    ),
                                    (
                                        "Dépenses payées",
                                        -rapport.Synthese.TotalDepensesPayees
                                    ),
                                    (
                                        "Dépenses engagées",
                                        -rapport.Synthese.TotalDepensesEngagees
                                    )
                                });
                        });

                        // GRAPHIQUE 2 : RÉSULTATS OPÉRATIONNELS
                        col.Item().Column(graphique =>
                        {
                            AfficherGraphiqueResultats(
                                graphique,
                                rapport);
                        });

                        // GRAPHIQUE 3 : RENDEMENTS IMMOBILIERS
                        col.Item().Column(graphique =>
                        {
                            AfficherGraphiqueRendements(
                                graphique,
                                rapport);
                        });

                        // GRAPHIQUE 4 : VENTILATION DES CHARGES
                        col.Item().Column(graphique =>
                        {
                            AfficherGraphiqueCharges(
                                graphique,
                                rapport);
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
    // GRAPHIQUE 1 : FLUX FINANCIERS
    // =========================================================

    private static void AfficherBarresFinancieres(
        ColumnDescriptor column,
        string titre,
        IReadOnlyList<(string Libelle, decimal Montant)> donnees)
    {
        column.Item()
            .PaddingTop(5)
            .Text(titre)
            .Bold()
            .FontSize(12)
            .FontColor("#1F6F54");

        var maximum = donnees
            .Select(x => Math.Abs(x.Montant))
            .DefaultIfEmpty(0)
            .Max();

        if (maximum == 0)
            maximum = 1;

        column.Item()
            .Border(1)
            .BorderColor("#D9E5DF")
            .Padding(10)
            .Column(graphique =>
            {
                graphique.Spacing(8);

                foreach (var donnee in donnees)
                {
                    graphique.Item().Column(ligne =>
                    {
                        ligne.Item().Row(row =>
                        {
                            row.RelativeItem()
                                .Text(donnee.Libelle)
                                .FontSize(8);

                            row.ConstantItem(125)
                                .AlignRight()
                                .Text(F(donnee.Montant))
                                .Bold()
                                .FontSize(8);
                        });

                        ligne.Item()
                            .Height(12)
                            .Row(barre =>
                            {
                                var proportion = Math.Min(
                                    Math.Abs(donnee.Montant) / maximum,
                                    1m);

                                var poidsBarre = Math.Max(
                                    1,
                                    (int)Math.Round(proportion * 1000));

                                var poidsFond = Math.Max(
                                    1,
                                    1000 - poidsBarre);

                                barre.RelativeItem((uint)poidsBarre)
                                    .Background(
                                        donnee.Montant < 0
                                            ? "#DC6B6B"
                                            : "#1F9D70");

                                barre.RelativeItem((uint)poidsFond)
                                    .Background("#EDF2EF");
                            });
                    });
                }
            });
    }

    // =========================================================
    // GRAPHIQUE 2 : RÉSULTATS OPÉRATIONNELS PAR BIEN
    // =========================================================

    private static void AfficherGraphiqueResultats(
        ColumnDescriptor column,
        RapportRentabiliteDto rapport)
    {
        column.Item()
            .PaddingTop(5)
            .Text("2. Résultat opérationnel par bien immobilier")
            .Bold()
            .FontSize(12)
            .FontColor("#1F6F54");

        var biens = rapport.Biens
            .OrderBy(b => b.Nom)
            .ToList();

        if (!biens.Any())
        {
            column.Item()
                .Text("Aucun bien immobilier disponible.")
                .Italic()
                .FontSize(8);

            return;
        }

        var maximum = biens
            .SelectMany(b => new[]
            {
                Math.Abs(b.ResultatOperationnelTresorerie),
                Math.Abs(b.ResultatOperationnelEngage)
            })
            .DefaultIfEmpty(0)
            .Max();

        if (maximum == 0)
            maximum = 1;

        column.Item()
            .Border(1)
            .BorderColor("#D9E5DF")
            .Padding(10)
            .Column(graphique =>
            {
                graphique.Spacing(10);

                foreach (var bien in biens)
                {
                    graphique.Item()
                        .Text($"{bien.Reference} - {bien.Nom}")
                        .Bold()
                        .FontSize(9);

                    AfficherBarreComparative(
                        graphique,
                        "Trésorerie",
                        bien.ResultatOperationnelTresorerie,
                        F(bien.ResultatOperationnelTresorerie),
                        maximum,
                        "#1F9D70");

                    AfficherBarreComparative(
                        graphique,
                        "Engagé",
                        bien.ResultatOperationnelEngage,
                        F(bien.ResultatOperationnelEngage),
                        maximum,
                        "#F59E0B");
                }
            });

        column.Item()
            .Text("Vert : résultat de trésorerie — Orange : résultat engagé.")
            .FontSize(7)
            .Italic()
            .FontColor(Colors.Grey.Darken1);
    }

    // =========================================================
    // GRAPHIQUE 3 : RENDEMENTS IMMOBILIERS
    // =========================================================

    private static void AfficherGraphiqueRendements(
        ColumnDescriptor column,
        RapportRentabiliteDto rapport)
    {
        column.Item()
            .PaddingTop(5)
            .Text("3. Rendement immobilier par bien")
            .Bold()
            .FontSize(12)
            .FontColor("#1F6F54");

        var biens = rapport.Biens
            .Where(b =>
                b.RendementSurAcquisition.HasValue ||
                b.RendementSurValeurEstimee.HasValue)
            .OrderBy(b => b.Nom)
            .ToList();

        if (!biens.Any())
        {
            column.Item()
                .Text("Aucun rendement calculable sur la période.")
                .Italic()
                .FontSize(8);

            return;
        }

        var maximum = biens
            .SelectMany(b => new[]
            {
                Math.Abs(b.RendementSurAcquisition ?? 0),
                Math.Abs(b.RendementSurValeurEstimee ?? 0)
            })
            .DefaultIfEmpty(0)
            .Max();

        if (maximum == 0)
            maximum = 1;

        column.Item()
            .Border(1)
            .BorderColor("#D9E5DF")
            .Padding(10)
            .Column(graphique =>
            {
                graphique.Spacing(10);

                foreach (var bien in biens)
                {
                    graphique.Item()
                        .Text($"{bien.Reference} - {bien.Nom}")
                        .Bold()
                        .FontSize(9);

                    AfficherBarreComparative(
                        graphique,
                        "Acquisition",
                        bien.RendementSurAcquisition ?? 0,
                        Pourcentage(bien.RendementSurAcquisition),
                        maximum,
                        "#2563EB");

                    AfficherBarreComparative(
                        graphique,
                        "Valeur estimée",
                        bien.RendementSurValeurEstimee ?? 0,
                        Pourcentage(bien.RendementSurValeurEstimee),
                        maximum,
                        "#8B5CF6");
                }
            });

        column.Item()
            .Text(
                "Bleu : rendement sur valeur d'acquisition — Violet : rendement sur valeur estimée.")
            .FontSize(7)
            .Italic()
            .FontColor(Colors.Grey.Darken1);
    }

    // =========================================================
    // GRAPHIQUE 4 : VENTILATION DES CHARGES
    // =========================================================

    private static void AfficherGraphiqueCharges(
        ColumnDescriptor column,
        RapportRentabiliteDto rapport)
    {
        column.Item()
            .PaddingTop(5)
            .Text("4. Ventilation des dépenses par catégorie")
            .Bold()
            .FontSize(12)
            .FontColor("#1F6F54");

        var charges = rapport.Biens
            .SelectMany(b => b.VentilationCharges)
            .GroupBy(c => c.TypeCharge)
            .Select(g => new
            {
                TypeCharge = g.Key,
                MontantEngage = g.Sum(c => c.MontantEngage),
                MontantPaye = g.Sum(c => c.MontantPaye),
                NombreDepenses = g.Sum(c => c.NombreDepenses)
            })
            .OrderByDescending(c => c.MontantEngage + c.MontantPaye)
            .ToList();

        if (!charges.Any())
        {
            column.Item()
                .Text("Aucune dépense enregistrée sur la période.")
                .Italic()
                .FontSize(8);

            return;
        }

        var maximum = charges
            .SelectMany(c => new[]
            {
                Math.Abs(c.MontantEngage),
                Math.Abs(c.MontantPaye)
            })
            .DefaultIfEmpty(0)
            .Max();

        if (maximum == 0)
            maximum = 1;

        column.Item()
            .Border(1)
            .BorderColor("#D9E5DF")
            .Padding(10)
            .Column(graphique =>
            {
                graphique.Spacing(10);

                foreach (var charge in charges)
                {
                    graphique.Item()
                        .Text(
                            $"{charge.TypeCharge} ({charge.NombreDepenses} dépense(s))")
                        .Bold()
                        .FontSize(9);

                    AfficherBarreComparative(
                        graphique,
                        "Engagé",
                        charge.MontantEngage,
                        F(charge.MontantEngage),
                        maximum,
                        "#F59E0B");

                    AfficherBarreComparative(
                        graphique,
                        "Payé",
                        charge.MontantPaye,
                        F(charge.MontantPaye),
                        maximum,
                        "#0D9488");
                }
            });

        column.Item()
            .Text("Orange : dépenses engagées — Turquoise : dépenses payées.")
            .FontSize(7)
            .Italic()
            .FontColor(Colors.Grey.Darken1);
    }

    // =========================================================
    // MÉTHODE COMMUNE : BARRE COMPARATIVE
    // =========================================================

    private static void AfficherBarreComparative(
        ColumnDescriptor column,
        string libelle,
        decimal montant,
        string valeurAffichee,
        decimal maximum,
        string couleur)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(85)
                .AlignMiddle()
                .Text(libelle)
                .FontSize(8);

            row.RelativeItem()
                .Column(barre =>
                {
                    var proportion = maximum > 0
                        ? Math.Min(Math.Abs(montant) / maximum, 1m)
                        : 0m;

                    var poidsBarre = Math.Max(
                        1,
                        (int)Math.Round(proportion * 1000));

                    var poidsFond = Math.Max(
                        1,
                        1000 - poidsBarre);

                    barre.Item()
                        .Height(10)
                        .Row(ligne =>
                        {
                            ligne.RelativeItem((uint)poidsBarre)
                                .Background(
                                    montant < 0
                                        ? "#DC6B6B"
                                        : couleur);

                            ligne.RelativeItem((uint)poidsFond)
                                .Background("#EDF2EF");
                        });
                });

            row.ConstantItem(115)
                .AlignRight()
                .AlignMiddle()
                .Text(valeurAffichee)
                .FontSize(8);
        });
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
