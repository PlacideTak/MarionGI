using MarionGI.Application.Dtos.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Text;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportMaintenancePdfBuilder
{
    private static readonly CultureInfo CultureFr =
        CultureInfo.GetCultureInfo("fr-FR");

    private static readonly string[] Couleurs =
    [
        "#2563EB",
        "#16A34A",
        "#F59E0B",
        "#DC2626",
        "#7C3AED",
        "#0891B2",
        "#EA580C"
    ];

    public static byte[] Generer(RapportMaintenanceDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);

                page.DefaultTextStyle(x =>
                    x.FontSize(9).FontFamily("Arial"));

                page.Header().Element(ConstruireEntete);

                page.Content().Column(column =>
                {
                    column.Spacing(14);

                    // TITRE ET PÉRIODE
                    column.Item().PaddingTop(10).Column(titre =>
                    {
                        titre.Item()
                            .Text("RAPPORT DE MAINTENANCE")
                            .FontSize(20)
                            .Bold()
                            .FontColor("#1E3A8A");

                        titre.Item()
                            .Text("Analyse des incidents et des interventions")
                            .FontSize(10)
                            .FontColor("#64748B");

                        titre.Item()
                            .PaddingTop(4)
                            .Text(
                                $"Période : {Date(rapport.DateDebut)} au {Date(rapport.DateFin)}")
                            .Bold();
                    });

                    // 1. SYNTHÈSE
                    Section(column, "1. Synthèse générale");

                    column.Item().Element(c =>
                        TableauSynthese(c, rapport.Synthese));

                    // 2. GRAPHIQUES
                    Section(column, "2. Analyse des incidents");

                    // Répartition par catégorie : circulaire
                    GraphiqueCirculaire(
                        column,
                        "Incidents par catégorie",
                        rapport.RepartitionCategories.Select(x =>
                            (x.Categorie, x.NombreIncidents, x.Pourcentage)));

                    // Répartition par priorité : barres verticales
                    GraphiquePriorites(
                        column,
                        rapport.RepartitionPriorites.Select(x =>
                            (x.Priorite, x.NombreIncidents, x.Pourcentage)));

                    // Répartition par statut : circulaire
                    GraphiqueCirculaire(
                        column,
                        "État des incidents",
                        rapport.RepartitionStatuts.Select(x =>
                            (x.Statut, x.NombreIncidents, x.Pourcentage)));

                    // Évolution mensuelle
                    column.Item().Element(c =>
                        GraphiqueEvolution(c, rapport.EvolutionMensuelle));

                    // Incidents par immeuble
                    column.Item().Element(c =>
                        GraphiqueBiens(c, rapport.IncidentsParBien));

                    // 3. INTERVENTIONS
                    Section(column, "3. Analyse des interventions");

                    column.Item().Element(c =>
                        TableauInterventions(c, rapport.Interventions));

                    // 4. IMPUTABILITÉ
                    Section(column, "4. Imputabilité des incidents");

                    column.Item().Element(c =>
                        TableauImputabilite(c, rapport.Imputabilite));

                    // 5. DÉTAIL PAR BIEN
                    Section(column, "5. Détail par immeuble");

                    column.Item().Element(c =>
                        TableauBiens(c, rapport.IncidentsParBien));
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("MarionGI | Rapport de maintenance | Page ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    // =========================================================
    // ENTÊTE
    // =========================================================

    private static void ConstruireEntete(IContainer container)
    {
        container
            .BorderBottom(1)
            .BorderColor("#CBD5E1")
            .PaddingBottom(8)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text("MarionGI")
                    .FontSize(13)
                    .Bold()
                    .FontColor("#1E3A8A");

                row.ConstantItem(150)
                    .AlignRight()
                    .Text($"Généré le {DateTime.Now:dd/MM/yyyy}")
                    .FontSize(8)
                    .FontColor("#64748B");
            });
    }

    // =========================================================
    // TITRES DE SECTION
    // =========================================================

    private static void Section(
        ColumnDescriptor column,
        string titre)
    {
        column.Item()
            .PaddingTop(5)
            .BorderBottom(1)
            .BorderColor("#CBD5E1")
            .PaddingBottom(5)
            .Text(titre)
            .FontSize(13)
            .Bold()
            .FontColor("#1E3A8A");
    }

    // =========================================================
    // SYNTHÈSE
    // =========================================================

    private static void TableauSynthese(
        IContainer container,
        SyntheseMaintenanceDto s)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            Ligne(table, "Nombre total d'incidents",
                s.NombreIncidents.ToString());

            Ligne(table, "Incidents ouverts",
                s.NombreOuverts.ToString());

            Ligne(table, "Incidents en cours",
                s.NombreEnCours.ToString());

            Ligne(table, "En attente de validation",
                s.NombreEnAttenteValidation.ToString());

            Ligne(table, "Incidents résolus",
                s.NombreResolus.ToString());

            Ligne(table, "Incidents clôturés",
                s.NombreClotures.ToString());

            Ligne(table, "Incidents non résolus",
                s.NombreNonResolus.ToString());

            Ligne(table, "Taux de résolution",
                Pourcentage(s.TauxResolution));

            Ligne(table, "Coût estimé total",
                Argent(s.CoutEstimeTotal));

            Ligne(table, "Total des devis",
                Argent(s.TotalDevis));

            Ligne(table, "Total des factures",
                Argent(s.TotalFactures));
        });
    }

    // =========================================================
    // GRAPHIQUES CIRCULAIRES
    // Catégories et statuts
    // =========================================================

    private static void GraphiqueCirculaire(
        ColumnDescriptor column,
        string titre,
        IEnumerable<(string Label, int Value, decimal Percentage)> donnees)
    {
        var liste = donnees
            .Where(x => x.Value > 0)
            .ToList();

        column.Item().Column(chart =>
        {
            chart.Item()
                .Text(titre)
                .Bold()
                .FontSize(10);

            if (liste.Count == 0)
            {
                chart.Item()
                    .Text("Aucune donnée disponible.")
                    .Italic()
                    .FontColor("#64748B");

                return;
            }

            chart.Item()
                .PaddingTop(5)
                .Svg(CreerSvgCirculaire(liste))
                .FitWidth();
        });
    }

    private static string CreerSvgCirculaire(
        IReadOnlyList<(string Label, int Value, decimal Percentage)> donnees)
    {
        if (donnees.Count == 0)
            return string.Empty;

        const int largeur = 700;
        const double centreX = 350;
        const double centreY = 95;
        const double rayon = 68;

        int total = donnees.Sum(x => x.Value);

        if (total <= 0)
            return string.Empty;

        const int colonnes = 2;
        const int hauteurLigne = 24;

        int lignes = (int)Math.Ceiling(
            donnees.Count / (double)colonnes);

        int hauteur = 185 + lignes * hauteurLigne;

        var svg = new StringBuilder();

        svg.Append($"""
    <svg xmlns="http://www.w3.org/2000/svg"
         width="{largeur}"
         height="{hauteur}"
         viewBox="0 0 {largeur} {hauteur}">

        <rect x="0" y="0"
              width="{largeur}"
              height="{hauteur}"
              fill="#FFFFFF"/>
    """);

        // DIAGRAMME CIRCULAIRE

        double angleDepart = -90;

        for (int i = 0; i < donnees.Count; i++)
        {
            var item = donnees[i];

            double angle = (double)item.Value / total * 360;
            double angleFin = angleDepart + angle;

            string couleur = Couleurs[i % Couleurs.Length];

            if (donnees.Count == 1)
            {
                // Un cercle complet est dessiné avec deux arcs.
                svg.Append($"""
                <path d="
                    M {Svg(centreX)} {Svg(centreY - rayon)}
                    A {Svg(rayon)} {Svg(rayon)} 0 1 1 {Svg(centreX)} {Svg(centreY + rayon)}
                    A {Svg(rayon)} {Svg(rayon)} 0 1 1 {Svg(centreX)} {Svg(centreY - rayon)}
                    Z"
                    fill="{couleur}"
                    stroke="#FFFFFF"
                    stroke-width="2"/>
                """);
            }
            else
            {
                double x1 = centreX +
                    rayon * Math.Cos(angleDepart * Math.PI / 180);

                double y1 = centreY +
                    rayon * Math.Sin(angleDepart * Math.PI / 180);

                double x2 = centreX +
                    rayon * Math.Cos(angleFin * Math.PI / 180);

                double y2 = centreY +
                    rayon * Math.Sin(angleFin * Math.PI / 180);

                int grandArc = angle > 180 ? 1 : 0;

                svg.Append($"""
                <path d="
                    M {Svg(centreX)} {Svg(centreY)}
                    L {Svg(x1)} {Svg(y1)}
                    A {Svg(rayon)} {Svg(rayon)} 0 {grandArc} 1 {Svg(x2)} {Svg(y2)}
                    Z"
                    fill="{couleur}"
                    stroke="#FFFFFF"
                    stroke-width="2"/>
                """);
            }

            angleDepart = angleFin;
        }

        // LÉGENDE SOUS LE DIAGRAMME

        for (int i = 0; i < donnees.Count; i++)
        {
            var item = donnees[i];

            int colonne = i % colonnes;
            int ligne = i / colonnes;

            int x = 20 + colonne * 345;
            int y = 185 + ligne * hauteurLigne;

            string couleur = Couleurs[i % Couleurs.Length];

            string texte =
                $"{item.Label} : {item.Value} ({Pourcentage(item.Percentage)})";

            svg.Append($"""
            <rect x="{x}"
                  y="{y - 11}"
                  width="11"
                  height="11"
                  rx="2"
                  fill="{couleur}"/>

            <text x="{x + 18}"
                  y="{y}"
                  font-size="11"
                  fill="#475569">
                {Echapper(texte)}
            </text>
            """);
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // GRAPHIQUE PAR PRIORITÉ
    // Barres verticales, sans légende
    // =========================================================

    private static void GraphiquePriorites(
        ColumnDescriptor column,
        IEnumerable<(string Label, int Value, decimal Percentage)> donnees)
    {
        var liste = donnees.ToList();

        column.Item().Column(chart =>
        {
            chart.Item()
                .Text("Incidents par priorité")
                .Bold()
                .FontSize(10);

            if (liste.Count == 0)
            {
                chart.Item()
                    .Text("Aucune donnée disponible.")
                    .Italic()
                    .FontColor("#64748B");

                return;
            }

            chart.Item()
                .PaddingTop(5)
                .Svg(CreerSvgPriorites(liste))
                .FitWidth();
        });
    }

    private static string CreerSvgPriorites(
        IReadOnlyList<(string Label, int Value, decimal Percentage)> donnees)
    {
        const int largeur = 700;
        const int hauteur = 235;

        const double gauche = 55;
        const double droite = 670;
        const double haut = 20;
        const double bas = 175;

        int maximum = Math.Max(
            1,
            donnees.Max(x => x.Value));

        double espace = (droite - gauche) / donnees.Count;
        double largeurBarre = Math.Min(65, espace * 0.55);

        var svg = new StringBuilder();

        svg.Append($"""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="{largeur}"
             height="{hauteur}"
             viewBox="0 0 {largeur} {hauteur}">

            <rect width="100%" height="100%" fill="#FFFFFF"/>

            <line x1="{Svg(gauche)}"
                  y1="{Svg(bas)}"
                  x2="{Svg(droite)}"
                  y2="{Svg(bas)}"
                  stroke="#CBD5E1"/>
        """);

        // Graduations horizontales discrètes
        for (int i = 0; i <= 4; i++)
        {
            double y = bas - i * (bas - haut) / 4;

            svg.Append($"""
                <line x1="{Svg(gauche)}"
                      y1="{Svg(y)}"
                      x2="{Svg(droite)}"
                      y2="{Svg(y)}"
                      stroke="#E2E8F0"
                      stroke-dasharray="3,3"/>

                <text x="42"
                      y="{Svg(y + 4)}"
                      text-anchor="end"
                      font-size="9"
                      fill="#64748B">
                    {Math.Round(maximum * i / 4.0)}
                </text>
                """);
        }

        for (int i = 0; i < donnees.Count; i++)
        {
            var item = donnees[i];

            double centreX = gauche + espace * (i + 0.5);

            double hauteurBarre =
                (double)item.Value / maximum * (bas - haut);

            double y = bas - hauteurBarre;

            string couleur = Couleurs[i % Couleurs.Length];

            svg.Append($"""
                <rect x="{Svg(centreX - largeurBarre / 2)}"
                      y="{Svg(y)}"
                      width="{Svg(largeurBarre)}"
                      height="{Svg(hauteurBarre)}"
                      rx="5"
                      fill="{couleur}"/>

                <text x="{Svg(centreX)}"
                      y="{Svg(Math.Max(12, y - 7))}"
                      text-anchor="middle"
                      font-size="11"
                      fill="#334155">
                    {item.Value}
                </text>

                <text x="{Svg(centreX)}"
                      y="195"
                      text-anchor="middle"
                      font-size="11"
                      fill="#475569">
                    {Echapper(item.Label)}
                </text>
                """);
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // ÉVOLUTION MENSUELLE
    // =========================================================

    private static void GraphiqueEvolution(
        IContainer container,
        List<EvolutionMensuelleIncidentsDto> donnees)
    {
        container.Column(column =>
        {
            column.Item()
                .Text("Évolution mensuelle des incidents")
                .Bold()
                .FontSize(10);

            if (donnees.Count == 0)
            {
                column.Item()
                    .Text("Aucune donnée disponible.")
                    .Italic();

                return;
            }

            column.Item()
                .PaddingTop(5)
                .Svg(CreerGraphiqueEvolution(donnees))
                .FitWidth();

            column.Item()
                .Text("Bleu : incidents déclarés | Vert : incidents résolus")
                .FontSize(8)
                .FontColor("#64748B");
        });
    }

    private static string CreerGraphiqueEvolution(
        List<EvolutionMensuelleIncidentsDto> donnees)
    {
        const int largeur = 700;
        const int hauteur = 230;
        const double gauche = 45;
        const double haut = 20;
        const double bas = 165;
        const double droite = 665;

        int maximum = Math.Max(
            1,
            donnees.Max(x =>
                Math.Max(x.NombreIncidents, x.NombreResolus)));

        double espace = donnees.Count > 1
            ? (droite - gauche) / (donnees.Count - 1)
            : 0;

        var incidents = new StringBuilder();
        var resolus = new StringBuilder();
        var labels = new StringBuilder();
        var graduations = new StringBuilder();

        for (int i = 0; i < donnees.Count; i++)
        {
            double x = donnees.Count == 1
                ? (gauche + droite) / 2
                : gauche + i * espace;

            double yIncidents = bas -
                (double)donnees[i].NombreIncidents /
                maximum * (bas - haut);

            double yResolus = bas -
                (double)donnees[i].NombreResolus /
                maximum * (bas - haut);

            incidents.Append($"{Svg(x)},{Svg(yIncidents)} ");
            resolus.Append($"{Svg(x)},{Svg(yResolus)} ");

            graduations.Append($"""
                <line x1="{Svg(x)}"
                      y1="{Svg(haut)}"
                      x2="{Svg(x)}"
                      y2="{Svg(bas)}"
                      stroke="#F1F5F9"
                      stroke-width="1"/>
                """);

            // Si plus de 12 mois, on affiche un mois sur deux.
            bool afficherLabel =
                donnees.Count <= 12 ||
                i % 2 == 0 ||
                i == donnees.Count - 1;

            if (afficherLabel)
            {
                string mois = AbregerMois(
                    donnees[i].LibelleMois);

                labels.Append($"""
                    <text x="{Svg(x)}"
                          y="185"
                          text-anchor="middle"
                          font-size="10"
                          fill="#475569">
                        {Echapper(mois)}
                    </text>
                    """);
            }
        }

        return $"""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="{largeur}"
             height="{hauteur}"
             viewBox="0 0 {largeur} {hauteur}">

            <rect width="100%" height="100%" fill="#FFFFFF"/>

            {graduations}

            <line x1="{Svg(gauche)}"
                  y1="{Svg(haut)}"
                  x2="{Svg(gauche)}"
                  y2="{Svg(bas)}"
                  stroke="#CBD5E1"/>

            <line x1="{Svg(gauche)}"
                  y1="{Svg(bas)}"
                  x2="{Svg(droite)}"
                  y2="{Svg(bas)}"
                  stroke="#CBD5E1"/>

            <polyline points="{incidents}"
                      fill="none"
                      stroke="#3b82f6"
                      stroke-width="3"
                      stroke-linejoin="round"
                      stroke-linecap="round"/>

            <polyline points="{resolus}"
                      fill="none"
                      stroke="#16a34a"
                      stroke-width="3"
                      stroke-linejoin="round"
                      stroke-linecap="round"/>

            {labels}

        </svg>
        """;
    }

    private static string AbregerMois(string? libelle)
    {
        if (string.IsNullOrWhiteSpace(libelle))
            return string.Empty;

        string[] mois =
        [
            "janvier", "février", "mars", "avril",
            "mai", "juin", "juillet", "août",
            "septembre", "octobre", "novembre", "décembre"
        ];

        string[] abreviations =
        [
            "Jan", "Fév", "Mar", "Avr",
            "Mai", "Juin", "Juil", "Août",
            "Sep", "Oct", "Nov", "Déc"
        ];

        string valeur = libelle.Trim();

        for (int i = 0; i < mois.Length; i++)
        {
            if (valeur.StartsWith(
                mois[i],
                StringComparison.OrdinalIgnoreCase))
            {
                return abreviations[i] +
                    valeur.Substring(mois[i].Length);
            }
        }

        return valeur;
    }

    // =========================================================
    // INCIDENTS PAR BIEN
    // =========================================================

    private static void GraphiqueBiens(
        IContainer container,
        List<IncidentParBienDto> donnees)
    {
        container.Column(column =>
        {
            column.Item()
                .Text("Incidents par immeuble")
                .Bold()
                .FontSize(10);

            if (donnees.Count == 0)
            {
                column.Item()
                    .Text("Aucune donnée disponible.")
                    .Italic();

                return;
            }

            column.Item()
                .PaddingTop(5)
                .Svg(CreerGraphiqueBiens(donnees))
                .FitWidth();

            column.Item()
                .Text("Bleu : incidents | Vert : résolus | Orange : en cours")
                .FontSize(8)
                .FontColor("#64748B");
        });
    }

    private static string CreerGraphiqueBiens(
        List<IncidentParBienDto> donnees)
    {
        const int largeur = 700;
        const int hauteurLigne = 55;
        const int gauche = 190;
        const int largeurBarre = 390;

        int hauteur = Math.Max(
            80,
            donnees.Count * hauteurLigne + 15);

        int maximum = Math.Max(
            1,
            donnees.Max(x => x.NombreIncidents));

        var svg = new StringBuilder();

        svg.Append($"""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="{largeur}"
             height="{hauteur}"
             viewBox="0 0 {largeur} {hauteur}">

            <rect width="100%" height="100%" fill="#FFFFFF"/>
        """);

        for (int i = 0; i < donnees.Count; i++)
        {
            var bien = donnees[i];

            int y = 8 + i * hauteurLigne;

            int total = (int)(
                (double)bien.NombreIncidents /
                maximum * largeurBarre);

            int resolus = (int)(
                (double)bien.NombreResolus /
                maximum * largeurBarre);

            int enCours = (int)(
                (double)bien.NombreEnCours /
                maximum * largeurBarre);

            svg.Append($"""
            <text x="5"
                  y="{y + 20}"
                  font-size="12"
                  fill="#334155">
                {Echapper(bien.NomBien)}
            </text>

            <rect x="{gauche}"
                  y="{y}"
                  width="{largeurBarre}"
                  height="15"
                  rx="3"
                  fill="#E2E8F0"/>

            <rect x="{gauche}"
                  y="{y}"
                  width="{total}"
                  height="15"
                  rx="3"
                  fill="#3b82f6"/>

            <rect x="{gauche}"
                  y="{y + 19}"
                  width="{largeurBarre}"
                  height="10"
                  rx="3"
                  fill="#E2E8F0"/>

            <rect x="{gauche}"
                  y="{y + 19}"
                  width="{resolus}"
                  height="10"
                  rx="3"
                  fill="#16a34a"/>

            <rect x="{gauche}"
                  y="{y + 34}"
                  width="{largeurBarre}"
                  height="10"
                  rx="3"
                  fill="#f59e0b"/>

            <text x="{gauche + largeurBarre + 8}"
                  y="{y + 13}"
                  font-size="11"
                  fill="#0F172A">
                {bien.NombreIncidents}
            </text>
            """);
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // INTERVENTIONS
    // =========================================================

    private static void TableauInterventions(
        IContainer container,
        AnalyseInterventionsDto i)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            Ligne(table, "Prestataires affectés",
                i.NombrePrestatairesAffectes.ToString());

            Ligne(table, "Interventions assignées",
                i.NombreInterventionsAssignees.ToString());

            Ligne(table, "Interventions commencées",
                i.NombreInterventionsCommencees.ToString());

            Ligne(table, "Interventions terminées",
                i.NombreInterventionsTerminees.ToString());

            Ligne(table, "Total des devis",
                Argent(i.TotalDevis));

            Ligne(table, "Total des factures",
                Argent(i.TotalFactures));

            Ligne(table, "Durée moyenne d'intervention",
                $"{i.DureeMoyenneInterventionJours:N1} jours");
        });
    }

    // =========================================================
    // IMPUTABILITÉ
    // =========================================================

    private static void TableauImputabilite(
        IContainer container,
        AnalyseImputabiliteDto i)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                CelluleEntete(header.Cell(), "Imputabilité");
                CelluleEntete(header.Cell(), "Nombre");
                CelluleEntete(header.Cell(), "Pourcentage");
            });

            LigneTroisColonnes(
                table,
                "Société",
                i.NombreImputablesSociete.ToString(),
                Pourcentage(i.PourcentageSociete));

            LigneTroisColonnes(
                table,
                "Locataire",
                i.NombreImputablesLocataire.ToString(),
                Pourcentage(i.PourcentageLocataire));

            LigneTroisColonnes(
                table,
                "Indéterminée",
                i.NombreIndetermines.ToString(),
                Pourcentage(i.PourcentageIndetermine));
        });
    }

    // =========================================================
    // DÉTAIL PAR BIEN
    // =========================================================

    private static void TableauBiens(
        IContainer container,
        List<IncidentParBienDto> biens)
    {
        if (biens.Count == 0)
        {
            container.Text("Aucun immeuble concerné.");
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                CelluleEntete(header.Cell(), "Immeuble");
                CelluleEntete(header.Cell(), "Incidents");
                CelluleEntete(header.Cell(), "Résolus");
                CelluleEntete(header.Cell(), "En cours");
                CelluleEntete(header.Cell(), "Factures");
            });

            foreach (var bien in biens)
            {
                Cellule(table.Cell(), bien.NomBien);
                Cellule(table.Cell(), bien.NombreIncidents.ToString());
                Cellule(table.Cell(), bien.NombreResolus.ToString());
                Cellule(table.Cell(), bien.NombreEnCours.ToString());
                Cellule(table.Cell(), Argent(bien.TotalFactures));
            }
        });
    }

    // =========================================================
    // HELPERS TABLEAUX
    // =========================================================

    private static void Ligne(
        TableDescriptor table,
        string libelle,
        string valeur)
    {
        Cellule(table.Cell(), libelle);
        Cellule(table.Cell(), valeur, true);
    }

    private static void LigneTroisColonnes(
        TableDescriptor table,
        string a,
        string b,
        string c)
    {
        Cellule(table.Cell(), a);
        Cellule(table.Cell(), b);
        Cellule(table.Cell(), c);
    }

    private static void CelluleEntete(
        IContainer container,
        string texte)
    {
        container
            .Background("#1E3A8A")
            .Padding(6)
            .Text(texte)
            .FontColor("#FFFFFF")
            .Bold()
            .FontSize(8);
    }

    private static void Cellule(
        IContainer container,
        string texte,
        bool gras = false)
    {
        var cellule = container
            .BorderBottom(0.5f)
            .BorderColor("#E2E8F0")
            .Padding(6);

        if (gras)
            cellule.Text(texte).Bold();
        else
            cellule.Text(texte);
    }

    // =========================================================
    // FORMATAGE
    // =========================================================

    private static string Date(DateTime date)
        => date.ToString("dd/MM/yyyy", CultureFr);

    private static string Argent(decimal montant)
        => $"{montant.ToString("N0", CultureFr)} FCFA";

    private static string Pourcentage(decimal valeur)
        => $"{valeur.ToString("N1", CultureFr)} %";

    private static string Svg(double valeur)
        => valeur.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Echapper(string? valeur)
    {
        if (string.IsNullOrEmpty(valeur))
            return string.Empty;

        return valeur
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }
}
