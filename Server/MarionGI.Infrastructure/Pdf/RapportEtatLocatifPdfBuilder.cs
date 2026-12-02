using MarionGI.Application.Dtos.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportEtatLocatifPdfBuilder
{
    private static readonly CultureInfo Culture =
        CultureInfo.GetCultureInfo("fr-FR");

    public static byte[] Generer(RapportEtatLocatifDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(25);

                page.DefaultTextStyle(x => x
                    .FontFamily("Arial")
                    .FontSize(8));

                page.Header().Element(c =>
                    ConstruireEntete(c, rapport));

                page.Content().Element(c =>
                    ConstruireContenu(c, rapport));

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("MarionGI - État locatif | Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    // ============================================================
    // ENTÊTE
    // ============================================================

    private static void ConstruireEntete(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.Column(column =>
        {
            column.Item()
                .Text("MARIONGI")
                .FontSize(18)
                .Bold()
                .FontColor(Colors.Blue.Darken2);

            column.Item()
                .Text("ÉTAT LOCATIF DES BIENS IMMOBILIERS")
                .FontSize(14)
                .Bold();

            column.Item()
                .Text($"Situation au {FormatDate(rapport.DateRapport)}")
                .FontSize(9)
                .FontColor(Colors.Grey.Darken1);

            column.Item()
                .PaddingTop(8)
                .LineHorizontal(1)
                .LineColor(Colors.Grey.Lighten1);
        });
    }

    // ============================================================
    // CONTENU
    // ============================================================

    private static void ConstruireContenu(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.PaddingTop(12).Column(column =>
        {
            column.Spacing(12);

            column.Item().Element(c =>
                ConstruireSynthese(c, rapport));

            column.Item().Element(c =>
                ConstruireOccupation(c, rapport));

            column.Item().Element(c =>
                ConstruireSituationFinanciere(c, rapport));

            column.Item().Element(c =>
                ConstruireDetailsBiens(c, rapport));

            column.Item().Element(c =>
                ConstruireAnomalies(c, rapport));
        });
    }

    // ============================================================
    // 1. SYNTHÈSE GÉNÉRALE
    // ============================================================

    private static void ConstruireSynthese(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.Column(column =>
        {
            column.Item().Element(c =>
                TitreSection(c, "1. Synthèse générale"));

            column.Item().PaddingTop(6).Row(row =>
            {
                row.Spacing(8);

                CarteStatistique(
                    row.RelativeItem(),
                    "Biens immobiliers",
                    rapport.NombreBiens.ToString(Culture));

                CarteStatistique(
                    row.RelativeItem(),
                    "Unités locatives",
                    rapport.NombreUnites.ToString(Culture));

                CarteStatistique(
                    row.RelativeItem(),
                    "Unités louées",
                    rapport.NombreUnitesLouees.ToString(Culture));

                CarteStatistique(
                    row.RelativeItem(),
                    "Taux d'occupation",
                    FormatPourcentage(rapport.TauxOccupation));

                CarteStatistique(
                    row.RelativeItem(),
                    "Anomalies",
                    rapport.NombreAnomalies.ToString(Culture));
            });
        });
    }

    private static void CarteStatistique(
        IContainer container,
        string titre,
        string valeur)
    {
        container
            .Background(Colors.Grey.Lighten4)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(8)
            .Column(column =>
            {
                column.Item()
                    .Text(titre)
                    .FontSize(8)
                    .FontColor(Colors.Grey.Darken2);

                column.Item()
                    .PaddingTop(4)
                    .Text(valeur)
                    .FontSize(13)
                    .Bold()
                    .FontColor(Colors.Blue.Darken2);
            });
    }

    // ============================================================
    // 2. RÉPARTITION DES UNITÉS
    // ============================================================

    private static void ConstruireOccupation(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.Column(column =>
        {
            column.Item().Element(c =>
                TitreSection(c, "2. Répartition des unités locatives"));

            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                });

                EnteteCellule(table, "Statut");
                EnteteCellule(table, "Nombre");
                EnteteCellule(table, "Pourcentage");

                LigneOccupation(
                    table,
                    "Louées",
                    rapport.NombreUnitesLouees,
                    rapport.NombreUnites);

                LigneOccupation(
                    table,
                    "Disponibles",
                    rapport.NombreUnitesDisponibles,
                    rapport.NombreUnites);

                LigneOccupation(
                    table,
                    "Réservées",
                    rapport.NombreUnitesReservees,
                    rapport.NombreUnites);

                LigneOccupation(
                    table,
                    "En travaux",
                    rapport.NombreUnitesEnTravaux,
                    rapport.NombreUnites);
            });
        });
    }

    private static void LigneOccupation(
        TableDescriptor table,
        string statut,
        int nombre,
        int total)
    {
        Cellule(table, statut);
        Cellule(table, nombre.ToString(Culture));

        decimal pourcentage = total > 0
            ? (decimal)nombre / total * 100
            : 0;

        Cellule(table, FormatPourcentage(pourcentage));
    }

    // ============================================================
    // 3. SITUATION FINANCIÈRE
    // ============================================================

    private static void ConstruireSituationFinanciere(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.Column(column =>
        {
            column.Item().Element(c =>
                TitreSection(c, "3. Situation financière mensuelle"));

            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                EnteteCellule(table, "Indicateur");
                EnteteCellule(table, "Montant contractuel");
                EnteteCellule(table, "Montant potentiel");

                Cellule(table, "Loyers mensuels");

                Cellule(table, FormatMontant(
                    rapport.TotalLoyersMensuelsContractuels));

                Cellule(table, FormatMontant(
                    rapport.TotalLoyersMensuelsPotentiels));

                Cellule(table, "Charges locatives mensuelles");

                Cellule(table, FormatMontant(
                    rapport.TotalChargesLocativesMensuellesContractuelles));

                Cellule(table, FormatMontant(
                    rapport.TotalChargesLocativesMensuellesPotentielles));

                Cellule(table, "Total mensuel");

                Cellule(table, FormatMontant(
                    rapport.TotalLoyersMensuelsContractuels +
                    rapport.TotalChargesLocativesMensuellesContractuelles));

                Cellule(table, FormatMontant(
                    rapport.TotalLoyersMensuelsPotentiels +
                    rapport.TotalChargesLocativesMensuellesPotentielles));
            });

            column.Item()
                .PaddingTop(4)
                .Text("Montants exprimés en FCFA.")
                .FontSize(7)
                .Italic()
                .FontColor(Colors.Grey.Darken1);
        });
    }

    // ============================================================
    // 4. DÉTAIL DES BIENS
    // ============================================================

    private static void ConstruireDetailsBiens(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        container.Column(column =>
        {
            column.Item().Element(c =>
                TitreSection(c, "4. Détail des biens immobiliers"));

            if (rapport.Biens == null || rapport.Biens.Count == 0)
            {
                column.Item()
                    .PaddingTop(5)
                    .Text("Aucun bien immobilier à afficher.")
                    .Italic();

                return;
            }

            foreach (var bien in rapport.Biens)
            {
                column.Item()
                    .PaddingTop(10)
                    .Element(c => ConstruireDetailBien(c, bien));
            }
        });
    }

    private static void ConstruireDetailBien(
        IContainer container,
        BienEtatLocatifDto bien)
    {
        container.Column(column =>
        {
            column.Spacing(5);

            column.Item()
                .Background(Colors.Blue.Lighten4)
                .Padding(7)
                .Column(header =>
                {
                    header.Item()
                        .Text($"{bien.Nom} - {bien.Reference}")
                        .FontSize(10)
                        .Bold()
                        .FontColor(Colors.Blue.Darken3);

                    header.Item()
                        .Text(
                            $"{bien.TypeBien} | {bien.Adresse}, " +
                            $"{bien.Quartier}, {bien.Ville}")
                        .FontSize(8);
                });

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(1);
                });

                EnteteCellule(table, "Indicateur");
                EnteteCellule(table, "Total");
                EnteteCellule(table, "Louées");
                EnteteCellule(table, "Disponibles");
                EnteteCellule(table, "Réservées");
                EnteteCellule(table, "En travaux");

                Cellule(table, "Unités");
                Cellule(table, bien.NombreUnites.ToString(Culture));
                Cellule(table, bien.NombreUnitesLouees.ToString(Culture));
                Cellule(table, bien.NombreUnitesDisponibles.ToString(Culture));
                Cellule(table, bien.NombreUnitesReservees.ToString(Culture));
                Cellule(table, bien.NombreUnitesEnTravaux.ToString(Culture));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().Text(
                    $"Occupation : {FormatPourcentage(bien.TauxOccupation)}");

                row.RelativeItem().Text(
                    $"Anomalies : {bien.NombreAnomalies}");

                row.RelativeItem().Text(
                    $"Loyers contractuels : " +
                    FormatMontant(bien.TotalLoyersMensuelsContractuels));
            });

            column.Item().Text(
                $"Charges contractuelles : " +
                FormatMontant(
                    bien.TotalChargesLocativesMensuellesContractuelles));

            column.Item().Text(
                $"Loyers potentiels : " +
                FormatMontant(bien.TotalLoyersMensuelsPotentiels));

            column.Item().Text(
                $"Charges potentielles : " +
                FormatMontant(bien.TotalChargesLocativesMensuellesPotentielles));

            column.Item()
                .PaddingTop(5)
                .Text("Unités locatives")
                .Bold()
                .FontSize(9);

            if (bien.Unites == null || bien.Unites.Count == 0)
            {
                column.Item()
                    .Text("Aucune unité locative.")
                    .Italic();
            }
            else
            {
                column.Item().Element(c =>
                    ConstruireTableauUnites(c, bien.Unites));
            }
        });
    }

    // ============================================================
    // TABLEAU DES UNITÉS
    // ============================================================

    private static void ConstruireTableauUnites(
        IContainer container,
        List<UniteEtatLocatifDto> unites)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(1.5f);
            });

            EnteteCellule(table, "Référence");
            EnteteCellule(table, "Type");
            EnteteCellule(table, "Statut");
            EnteteCellule(table, "Locataire");
            EnteteCellule(table, "Contrat");
            EnteteCellule(table, "Début");
            EnteteCellule(table, "Fin");
            EnteteCellule(table, "Loyer");
            EnteteCellule(table, "Charges");
            EnteteCellule(table, "Anomalie");

            foreach (var unite in unites)
            {
                Cellule(table, unite.Reference);
                Cellule(table, unite.TypeUnite);
                Cellule(table, unite.Statut);
                Cellule(table, unite.NomLocataire ?? "-");
                Cellule(table, unite.ReferenceContrat ?? "-");

                Cellule(table, FormatDateNullable(
                    unite.DateDebutContrat));

                Cellule(table, FormatDateNullable(
                    unite.DateResiliation ?? unite.DateFinContrat));

                Cellule(table, FormatMontant(
                    unite.LoyerMensuelContractuel ?? 0));

                Cellule(table, FormatMontant(
                    unite.ChargesLocativesMensuellesContractuelles ?? 0));

                Cellule(
                    table,
                    unite.EstEnAnomalie
                        ? unite.DescriptionAnomalie ?? "À vérifier"
                        : "-");
            }
        });
    }

    // ============================================================
    // 5. ANOMALIES
    // ============================================================

    private static void ConstruireAnomalies(
        IContainer container,
        RapportEtatLocatifDto rapport)
    {
        var anomalies = rapport.Biens?
            .SelectMany(bien =>
                (bien.Unites ?? [])
                    .Where(unite => unite.EstEnAnomalie)
                    .Select(unite => new
                    {
                        Bien = bien.Nom,
                        Unite = unite.Reference,
                        Description = unite.DescriptionAnomalie
                    }))
            .ToList() ?? [];

        container.Column(column =>
        {
            column.Item().Element(c =>
                TitreSection(c, "5. Anomalies détectées"));

            if (anomalies.Count == 0)
            {
                column.Item()
                    .PaddingTop(5)
                    .Text("Aucune anomalie détectée.")
                    .FontColor(Colors.Green.Darken2)
                    .Bold();

                return;
            }

            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(4);
                });

                EnteteCellule(table, "Bien immobilier");
                EnteteCellule(table, "Unité");
                EnteteCellule(table, "Description");

                foreach (var anomalie in anomalies)
                {
                    Cellule(table, anomalie.Bien);
                    Cellule(table, anomalie.Unite);
                    Cellule(table, anomalie.Description ?? "À vérifier");
                }
            });
        });
    }

    // ============================================================
    // COMPOSANTS DE MISE EN PAGE
    // ============================================================

    private static void TitreSection(
        IContainer container,
        string titre)
    {
        container
            .Background(Colors.Grey.Lighten3)
            .Padding(6)
            .Text(titre)
            .Bold()
            .FontSize(10)
            .FontColor(Colors.Blue.Darken3);
    }

    private static void EnteteCellule(
        TableDescriptor table,
        string texte)
    {
        table.Cell()
            .Element(c => StyleCellule(c, true))
            .Text(texte)
            .Bold()
            .FontColor(Colors.White);
    }

    private static void Cellule(
        TableDescriptor table,
        string texte)
    {
        table.Cell()
            .Element(c => StyleCellule(c, false))
            .Text(texte);
    }

    private static IContainer StyleCellule(
        IContainer container,
        bool entete)
    {
        return container
            .Background(entete
                ? Colors.Blue.Darken2
                : Colors.White)
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(4)
            .PaddingHorizontal(3);
    }

    // ============================================================
    // FORMATAGE
    // ============================================================

    private static string FormatMontant(decimal montant)
    {
        return montant.ToString("N0", Culture) + " FCFA";
    }

    private static string FormatPourcentage(decimal valeur)
    {
        return valeur.ToString("N1", Culture) + " %";
    }

    private static string FormatDate(DateTime date)
    {
        return date.ToString("dd/MM/yyyy", Culture);
    }

    private static string FormatDateNullable(DateTime? date)
    {
        return date.HasValue
            ? FormatDate(date.Value)
            : "-";
    }
}
