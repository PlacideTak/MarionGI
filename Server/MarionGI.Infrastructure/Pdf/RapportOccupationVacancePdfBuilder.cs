using MarionGI.Application.Dtos.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Security;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportOccupationVacancePdfBuilder
{
    private static readonly CultureInfo Culture =
        CultureInfo.GetCultureInfo("fr-FR");

    private const string Vert = "#1F6F54";
    private const string Bordure = "#D9E5DF";

    public static byte[] Generer(
        RapportOccupationVacanceDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.EnableDebugging = true;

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
                                .FontColor(Vert);

                            col.Item()
                                .Text("Gestion immobilière")
                                .FontSize(8)
                                .FontColor(Colors.Grey.Darken1);
                        });

                        row.RelativeItem().AlignRight().Column(col =>
                        {
                            col.Item()
                                .Text("RAPPORT D'OCCUPATION ET DE VACANCE")
                                .Bold()
                                .FontSize(11)
                                .FontColor(Vert);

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
                        .LineColor(Vert);
                });

                // CONTENU
                page.Content()
                    .PaddingVertical(15)
                    .Column(col =>
                    {
                        col.Spacing(12);

                        // SYNTHÈSE
                        TitreSection(col, "Synthèse de l'occupation");

                        col.Item()
                            .Border(1)
                            .BorderColor(Bordure)
                            .Padding(10)
                            .Column(synthese =>
                            {
                                synthese.Spacing(6);

                                AfficherIndicateur(
                                    synthese,
                                    "Nombre total d'unités",
                                    N(rapport.Synthese.NombreTotalUnites));

                                AfficherIndicateur(
                                    synthese,
                                    "Unités louées",
                                    N(rapport.Synthese.NombreUnitesLouees));

                                AfficherIndicateur(
                                    synthese,
                                    "Unités disponibles",
                                    N(rapport.Synthese.NombreUnitesDisponibles));

                                AfficherIndicateur(
                                    synthese,
                                    "Unités réservées",
                                    N(rapport.Synthese.NombreUnitesReservees));

                                AfficherIndicateur(
                                    synthese,
                                    "Unités en travaux",
                                    N(rapport.Synthese.NombreUnitesEnTravaux));

                                AfficherIndicateur(
                                    synthese,
                                    "Unités exploitables",
                                    N(rapport.Synthese.NombreUnitesExploitables));

                                AfficherIndicateur(
                                    synthese,
                                    "Taux d'occupation actuel",
                                    P(rapport.Synthese.TauxOccupationActuel),
                                    true);

                                AfficherIndicateur(
                                    synthese,
                                    "Taux de vacance actuel",
                                    P(rapport.Synthese.TauxVacanceActuel),
                                    true);

                                AfficherIndicateur(
                                    synthese,
                                    "Taux d'occupation moyen sur la période",
                                    P(rapport.Synthese.TauxOccupationMoyenPeriode),
                                    true);

                                AfficherIndicateur(
                                    synthese,
                                    "Potentiel locatif mensuel",
                                    F(rapport.Synthese.PotentielLocatifMensuel),
                                    true);
                            });

                        // GRAPHIQUE : RÉPARTITION DES STATUTS
                        TitreSection(col, "Répartition des statuts");

                        if (rapport.RepartitionStatuts.Count > 0)
                        {
                            col.Item()
                                .Width(535)
                                .Height(205)
                                .Svg(GenererGraphiqueRepartition(
                                    rapport.RepartitionStatuts));

                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                });

                                table.Header(header =>
                                {
                                    CelluleEntete(header, "Statut");
                                    CelluleEntete(header, "Nombre");
                                    CelluleEntete(header, "Pourcentage");
                                });

                                foreach (var statut in rapport.RepartitionStatuts)
                                {
                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(statut.Libelle);

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(N(statut.NombreUnites));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .AlignRight()
                                        .Text(P(statut.Pourcentage));
                                }
                            });
                        }
                        else
                        {
                            MessageVide(col, "Aucune donnée de répartition disponible.");
                        }

                        // GRAPHIQUE : ÉVOLUTION MENSUELLE
                        TitreSection(col, "Évolution mensuelle de l'occupation");

                        if (rapport.EvolutionMensuelle.Count > 0)
                        {
                            col.Item()
                                .Width(535)
                                .Height(205)
                                .Svg(GenererGraphiqueEvolution(
                                    rapport.EvolutionMensuelle));

                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.3f);
                                    columns.RelativeColumn(1.3f);
                                    columns.RelativeColumn(1.3f);
                                    columns.RelativeColumn(1.3f);
                                });

                                table.Header(header =>
                                {
                                    CelluleEntete(header, "Mois");
                                    CelluleEntete(header, "Unités exploitables");
                                    CelluleEntete(header, "Unités occupées");
                                    CelluleEntete(header, "Occupation");
                                    CelluleEntete(header, "Vacance");
                                });

                                foreach (var mois in rapport.EvolutionMensuelle)
                                {
                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(mois.LibelleMois);

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(mois.NombreUnitesExploitablesMoyen.ToString("N1", Culture));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(mois.NombreUnitesOccupeesMoyen.ToString("N1", Culture));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(P(mois.TauxOccupation));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(P(mois.TauxVacance));
                                }
                            });
                        }
                        else
                        {
                            MessageVide(col, "Aucune évolution mensuelle disponible.");
                        }

                        // COMPARAISON DES BIENS
                        TitreSection(col, "Comparaison des biens immobiliers");

                        if (rapport.Biens.Count > 0)
                        {
                            col.Item()
                             .Width(535)
                             .Height(Math.Max(
                                 150,
                                 rapport.Biens.Count * 35 + 35))
                             .Svg(GenererGraphiqueBiens(rapport.Biens));

                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1.5f);
                                });

                                table.Header(header =>
                                {
                                    CelluleEntete(header, "Bien");
                                    CelluleEntete(header, "Total");
                                    CelluleEntete(header, "Louées");
                                    CelluleEntete(header, "Disponibles");
                                    CelluleEntete(header, "Réservées");
                                    CelluleEntete(header, "Travaux");
                                    CelluleEntete(header, "Occupation");
                                    CelluleEntete(header, "Potentiel mensuel");
                                });

                                foreach (var bien in rapport.Biens)
                                {
                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text($"{bien.NomBien}\n{bien.ReferenceBien}");

                                    table.Cell().Element(DataCellStyle)
                                        .Text(N(bien.NombreTotalUnites));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(N(bien.NombreUnitesLouees));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(N(bien.NombreUnitesDisponibles));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(N(bien.NombreUnitesReservees));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(N(bien.NombreUnitesEnTravaux));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(P(bien.TauxOccupation));

                                    table.Cell().Element(DataCellStyle)
                                        .Text(F(bien.PotentielLocatifMensuel));
                                }
                            });
                        }
                        else
                        {
                            MessageVide(col, "Aucun bien immobilier trouvé.");
                        }

                        // UNITÉS VACANTES
                        TitreSection(col, "Détail des unités vacantes");

                        if (rapport.UnitesVacantes.Count > 0)
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.5f);
                                });

                                table.Header(header =>
                                {
                                    CelluleEntete(header, "Bien");
                                    CelluleEntete(header, "Référence unité");
                                    CelluleEntete(header, "Type");
                                    CelluleEntete(header, "Statut");
                                    CelluleEntete(header, "Début vacance");
                                    CelluleEntete(header, "Jours");
                                    CelluleEntete(header, "Fin dernier contrat");
                                    CelluleEntete(header, "Loyer potentiel");
                                });

                                foreach (var unite in rapport.UnitesVacantes)
                                {
                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text($"{unite.NomBien}\n{unite.ReferenceBien}");

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(unite.ReferenceUnite);

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(unite.TypeUnite.ToString());

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(unite.Statut.ToString());

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(Date(unite.DateDebutVacance));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(unite.NombreJoursVacance?.ToString(Culture) ?? "—");

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(Date(unite.DateFinDernierContrat));

                                    table.Cell()
                                        .Element(DataCellStyle)
                                        .Text(F(unite.LoyerMensuelPotentiel));
                                }
                            });
                        }
                        else
                        {
                            MessageVide(col, "Aucune unité vacante trouvée.");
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
                                    .FontColor(Vert);

                                note.Item()
                                    .Text(
                                        "Le taux d'occupation est calculé à partir des unités louées " +
                                        "rapportées aux unités exploitables (louées et disponibles). " +
                                        "Les unités réservées et celles en travaux sont exclues de ce calcul.")
                                    .FontSize(8);

                                note.Item()
                                    .PaddingTop(4)
                                    .Text(
                                        "Le taux de vacance représente la proportion d'unités disponibles " +
                                        "parmi les unités exploitables. Le potentiel locatif mensuel " +
                                        "correspond à la somme des loyers potentiels des unités disponibles.")
                                    .FontSize(8);

                                note.Item()
                                    .PaddingTop(4)
                                    .Text(
                                        "L'évolution mensuelle présente les taux calculés sur les jours " +
                                        "de chaque mois compris dans la période sélectionnée.")
                                    .FontSize(8);
                            });
                    });

                // PIED DE PAGE
                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Rapport généré le ");

                        text.Span(
                                rapport.DateGeneration.ToString(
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
    // GRAPHIQUE EN ANNEAU : RÉPARTITION DES STATUTS
    // =========================================================

    private static string GenererGraphiqueRepartition(
        ICollection<RepartitionOccupationDto> donnees)
    {
        const int largeur = 600;
        const int hauteur = 230;
        const double rayon = 65;
        const double circonference = 2 * Math.PI * rayon;

        var couleurs = new[]
        {
            "#1F6F54",
            "#E0A526",
            "#4387B5",
            "#A65B5B"
        };

        var total = donnees.Sum(x => x.NombreUnites);
        var svg = new System.Text.StringBuilder();

        svg.Append(
            $"""<svg xmlns="http://www.w3.org/2000/svg" width="{largeur}" height="{hauteur}" viewBox="0 0 {largeur} {hauteur}">""");

        svg.Append("""<rect width="100%" height="100%" fill="#FFFFFF"/>""");

        double decalage = 0;

        for (int i = 0; i < donnees.Count; i++)
        {
            var valeur = donnees.ElementAt(i);
            var proportion = total > 0
                ? (double)valeur.NombreUnites / total
                : 0;

            var longueur = proportion * circonference;
            var couleur = couleurs[i % couleurs.Length];

            svg.Append(
                $"""<circle cx="120" cy="112" r="{rayon}" fill="none" stroke="{couleur}" stroke-width="25" stroke-dasharray="{longueur} {circonference - longueur}" stroke-dashoffset="{-decalage}" transform="rotate(-90 120 112)"/>""");

            decalage += longueur;
        }

        svg.Append(
            """<text x="120" y="108" text-anchor="middle" font-size="13" fill="#555555">Unités</text>""");

        svg.Append(
            $"""<text x="120" y="130" text-anchor="middle" font-size="22" font-weight="bold" fill="#1F6F54">{total}</text>""");

        for (int i = 0; i < donnees.Count; i++)
        {
            var valeur = donnees.ElementAt(i);
            var y = 55 + i * 38;
            var couleur = couleurs[i % couleurs.Length];

            svg.Append(
                $"""<rect x="245" y="{y - 11}" width="13" height="13" rx="2" fill="{couleur}"/>""");

            svg.Append(
                $"""<text x="267" y="{y}" font-size="12" fill="#333333">{E(valeur.Libelle)}</text>""");

            svg.Append(
                $"""<text x="555" y="{y}" text-anchor="end" font-size="12" font-weight="bold" fill="#333333">{valeur.NombreUnites} ({valeur.Pourcentage:N1} %)</text>""");
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // GRAPHIQUE : ÉVOLUTION MENSUELLE
    // =========================================================


    private static string GenererGraphiqueEvolution(
        ICollection<EvolutionOccupationMensuelleDto> donnees)
    {
        const int largeur = 600;
        const int hauteur = 230;
        const int gauche = 55;
        const int droite = 575;
        const int haut = 25;
        const int bas = 175;

        var liste = donnees.ToList();
        var svg = new System.Text.StringBuilder();

        svg.Append(
            $"""<svg xmlns="http://www.w3.org/2000/svg" width="{largeur}" height="{hauteur}" viewBox="0 0 {largeur} {hauteur}">""");

        svg.Append("""<rect width="100%" height="100%" fill="#FFFFFF"/>""");

        // GRILLE ET AXE VERTICAL
        for (int taux = 0; taux <= 100; taux += 25)
        {
            var y = bas - (taux / 100.0) * (bas - haut);

            svg.Append(
                $"""<line x1="{gauche}" y1="{y}" x2="{droite}" y2="{y}" stroke="#E5E5E5" stroke-width="1"/>""");

            svg.Append(
                $"""<text x="43" y="{y + 4}" text-anchor="end" font-size="9" fill="#666666">{taux}%</text>""");
        }

        if (liste.Count > 0)
        {
            var pointsOccupation = new List<string>();
            var pointsVacance = new List<string>();

            var positions = new List<(double X, double YOccupation, double YVacance)>();

            // CALCUL DES COORDONNÉES
            for (int i = 0; i < liste.Count; i++)
            {
                var x = liste.Count == 1
                    ? (gauche + droite) / 2.0
                    : gauche + i * (droite - gauche) / (double)(liste.Count - 1);

                var tauxOccupation = Math.Clamp(
                    (double)liste[i].TauxOccupation, 0, 100);

                var tauxVacance = Math.Clamp(
                    (double)liste[i].TauxVacance, 0, 100);

                var yOccupation = bas -
                    (tauxOccupation / 100.0) * (bas - haut);

                var yVacance = bas -
                    (tauxVacance / 100.0) * (bas - haut);

                pointsOccupation.Add($"{x},{yOccupation}");
                pointsVacance.Add($"{x},{yVacance}");

                positions.Add((x, yOccupation, yVacance));
            }

            // COURBE D'OCCUPATION : TRAIT CONTINU
            svg.Append(
                $"""<polyline points="{string.Join(" ", pointsOccupation)}" fill="none" stroke="#1F6F54" stroke-width="2.5"/>""");

            // COURBE DE VACANCE : TRAIT POINTILLÉ
            svg.Append(
                $"""<polyline points="{string.Join(" ", pointsVacance)}" fill="none" stroke="#D69B25" stroke-width="2.5" stroke-dasharray="6 4"/>""");

            // MARQUEURS ET LIBELLÉS DES MOIS
            foreach (var position in positions.Select((value, index) => new
            {
                value.X,
                value.YOccupation,
                value.YVacance,
                Mois = liste[index].LibelleMois
            }))
            {
                // Marqueur de vacance : losange
                svg.Append(
                    $"""<polygon points="{position.X},{position.YVacance - 5} {position.X + 5},{position.YVacance} {position.X},{position.YVacance + 5} {position.X - 5},{position.YVacance}" fill="#FFFFFF" stroke="#D69B25" stroke-width="2"/>""");

                // Marqueur d'occupation : cercle
                svg.Append(
                    $"""<circle cx="{position.X}" cy="{position.YOccupation}" r="2.8" fill="#1F6F54"/>""");

                // Mois abrégé
                svg.Append(
                    $"""<text x="{position.X}" y="195" text-anchor="middle" font-size="9" fill="#555555">{E(AbregerLibelleMois(position.Mois))}</text>""");
            }
        }

        // LÉGENDE
        svg.Append(
            """<line x1="175" y1="218" x2="205" y2="218" stroke="#1F6F54" stroke-width="3"/>""");

        svg.Append(
            """<circle cx="190" cy="218" r="3" fill="#1F6F54"/>""");

        svg.Append(
            """<text x="211" y="222" font-size="10" fill="#333333">Occupation</text>""");

        svg.Append(
            """<line x1="325" y1="218" x2="355" y2="218" stroke="#D69B25" stroke-width="2.5" stroke-dasharray="6 4"/>""");

        svg.Append(
            """<polygon points="340,213 345,218 340,223 335,218" fill="#FFFFFF" stroke="#D69B25" stroke-width="1.5"/>""");

        svg.Append(
            """<text x="361" y="222" font-size="10" fill="#333333">Vacance</text>""");

        svg.Append("</svg>");

        return svg.ToString();
    }


    private static string AbregerLibelleMois(string libelle)
    {
        if (string.IsNullOrWhiteSpace(libelle))
            return string.Empty;

        var parties = libelle.Trim().Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        var mois = parties[0].ToLowerInvariant();

        var abreviation = mois switch
        {
            var m when m.StartsWith("janv") => "Janv.",
            var m when m.StartsWith("févr") || m.StartsWith("fevr") => "Févr.",
            var m when m.StartsWith("mars") => "Mars",
            var m when m.StartsWith("avr") => "Avr.",
            var m when m.StartsWith("mai") => "Mai",
            var m when m.StartsWith("juin") => "Juin",
            var m when m.StartsWith("juil") => "Juil.",
            var m when m.StartsWith("août") || m.StartsWith("aout") => "Août",
            var m when m.StartsWith("sept") => "Sept.",
            var m when m.StartsWith("oct") => "Oct.",
            var m when m.StartsWith("nov") => "Nov.",
            var m when m.StartsWith("déc") || m.StartsWith("dec") => "Déc.",
            _ => mois.Length > 4 ? mois[..4] : mois
        };

        // Conserver l'année sur deux chiffres si elle est présente.
        if (parties.Length > 1 &&
            parties[1].Length == 4 &&
            int.TryParse(parties[1], out var annee))
        {
            abreviation += $" {annee % 100:00}";
        }

        return abreviation;
    }


    // =========================================================
    // GRAPHIQUE : COMPARAISON DES BIENS
    // =========================================================

    private static string GenererGraphiqueBiens(
        ICollection<OccupationBienDto> donnees)
    {
        var liste = donnees.ToList();

        const int largeur = 600;
        const int hauteurLigne = 35;
        const int gauche = 190;
        const int largeurBarre = 340;

        var hauteur = Math.Max(150, liste.Count * hauteurLigne + 35);

        var svg = new System.Text.StringBuilder();

        svg.Append(
            $"""<svg xmlns="http://www.w3.org/2000/svg" width="{largeur}" height="{hauteur}" viewBox="0 0 {largeur} {hauteur}">""");

        svg.Append("""<rect width="100%" height="100%" fill="#FFFFFF"/>""");

        for (int i = 0; i < liste.Count; i++)
        {
            var bien = liste[i];
            var y = 25 + i * hauteurLigne;

            var taux = Math.Clamp(
                (double)bien.TauxOccupation, 0, 100);

            var longueur = largeurBarre * taux / 100;

            var nom = string.IsNullOrWhiteSpace(bien.ReferenceBien)
                ? bien.NomBien
                : $"{bien.NomBien} ({bien.ReferenceBien})";

            svg.Append(
                $"""<text x="8" y="{y + 13}" font-size="10" fill="#333333">{E(nom)}</text>""");

            svg.Append(
                $"""<rect x="{gauche}" y="{y}" width="{largeurBarre}" height="17" rx="3" fill="#E8EEE9"/>""");

            svg.Append(
                $"""<rect x="{gauche}" y="{y}" width="{longueur}" height="17" rx="3" fill="#1F6F54"/>""");

            svg.Append(
                $"""<text x="550" y="{y + 13}" font-size="10" font-weight="bold" fill="#333333">{bien.TauxOccupation:N1} %</text>""");
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // COMPOSANTS ET FORMATAGE
    // =========================================================

    private static void TitreSection(
        ColumnDescriptor column,
        string titre)
    {
        column.Item()
            .PaddingTop(5)
            .Text(titre)
            .Bold()
            .FontSize(13)
            .FontColor(Vert);
    }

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
                    .FontColor(Vert);
            }
        });
    }

    private static void CelluleEntete(
        TableCellDescriptor header,
        string texte)
    {
        header.Cell()
            .Element(HeaderCellStyle)
            .Text(texte);
    }

    private static IContainer HeaderCellStyle(
        IContainer container)
    {
        return container
            .Background("#E8F3EE")
            .Border(1)
            .BorderColor("#B8CEC4")
            .Padding(4)
            .DefaultTextStyle(style =>
                style.Bold().FontSize(7));
    }

    private static IContainer DataCellStyle(
        IContainer container)
    {
        return container
            .Border(1)
            .BorderColor("#D9D9D9")
            .Padding(4)
            .DefaultTextStyle(style =>
                style.FontSize(7));
    }

    private static void MessageVide(
        ColumnDescriptor column,
        string message)
    {
        column.Item()
            .Text(message)
            .Italic()
            .FontColor(Colors.Grey.Darken1);
    }

    private static string N(int valeur)
    {
        return valeur.ToString("N0", Culture);
    }

    private static string P(decimal valeur)
    {
        return $"{valeur:N2} %";
    }

    private static string F(decimal montant)
    {
        return montant.ToString("N0", Culture) + " FCFA";
    }

    private static string Date(DateTime? date)
    {
        return date.HasValue
            ? date.Value.ToString("dd/MM/yyyy", Culture)
            : "—";
    }

    private static string E(string? valeur)
    {
        return SecurityElement.Escape(valeur ?? string.Empty)
            ?? string.Empty;
    }
}
