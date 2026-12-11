using MarionGI.Application.Dtos.Rapports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Text;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportPatrimoinePdfBuilder
{
    private static readonly CultureInfo CultureFr =
        CultureInfo.GetCultureInfo("fr-FR");

    private const string Bleu = "#1E3A8A";
    private const string Gris = "#64748B";
    private const string GrisClair = "#E2E8F0";
    private const string Vert = "#16A34A";
    private const string BleuClair = "#2563EB";
    private const string Orange = "#D97706";
    private const string Rouge = "#DC2626";

    public static byte[] Generer(RapportPatrimoineDto rapport)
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

                    // TITRE
                    column.Item()
                        .PaddingTop(10)
                        .Column(titre =>
                        {
                            titre.Item()
                                .Text("RAPPORT DU PATRIMOINE IMMOBILIER")
                                .FontSize(19)
                                .Bold()
                                .FontColor(Bleu);

                            titre.Item()
                                .Text("Analyse du patrimoine et de l'occupation locative")
                                .FontSize(10)
                                .FontColor(Gris);

                            titre.Item()
                                .PaddingTop(4)
                                .Text($"Situation au : {Date(rapport.DateReference)}")
                                .Bold();
                        });

                    // 1. SYNTHÈSE GÉNÉRALE
                    Section(column, "1. Synthèse générale");

                    column.Item().Element(c =>
                        TableauSynthese(c, rapport.Synthese));

                    // 2. ANALYSE DE L'OCCUPATION
                    Section(column, "2. État de l'occupation");

                    column.Item().Element(c =>
                        TableauOccupation(c, rapport.Synthese));

                    // 3. ANALYSE FINANCIÈRE
                    Section(column, "3. Situation financière mensuelle");

                    column.Item().Element(c =>
                        TableauFinancier(c, rapport.Synthese));

                    // 4. GRAPHIQUES
                    Section(column, "4. Analyse graphique du patrimoine immobilier");

                    column.Item().Element(c =>
                        GraphiquesPatrimoine(c, rapport));

                    // 5. CONTRATS ARRIVANT À EXPIRATION
                    var contratsExpiration =
                        ExtraireContratsExpiration(rapport);

                    Section(column, "5. Contrats arrivant à expiration");

                    column.Item().Element(c =>
                        TableauExpirations(c, contratsExpiration));

                    // 6. DÉTAIL DES BIENS
                    Section(column, "6. Détail du patrimoine immobilier");

                    if (rapport.Biens.Count == 0)
                    {
                        column.Item()
                            .Text("Aucun bien immobilier enregistré.")
                            .Italic()
                            .FontColor(Gris);
                    }
                    else
                    {
                        foreach (var bien in rapport.Biens)
                        {
                            column.Item().Element(c =>
                                TableauBien(c, bien));
                        }
                    }

                    // 7. UNITÉS SANS HISTORIQUE CONTRACTUEL
                    Section(column, "7. Unités sans historique contractuel");

                    column.Item().Element(c =>
                        TableauUnitesSansHistorique(c, rapport));
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("MarionGI | Rapport du patrimoine immobilier | Page ");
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
                    .FontColor(Bleu);

                row.ConstantItem(150)
                    .AlignRight()
                    .Text($"Généré le {DateTime.Now:dd/MM/yyyy}")
                    .FontSize(8)
                    .FontColor(Gris);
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
            .FontColor(Bleu);
    }

    // =========================================================
    // 1. SYNTHÈSE GÉNÉRALE
    // =========================================================

    private static void TableauSynthese(
        IContainer container,
        SynthesePatrimoineDto s)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn();
            });

            Ligne(table, "Nombre de biens immobiliers",
                s.NombreBiens.ToString());

            Ligne(table, "Nombre total d'unités",
                s.NombreUnites.ToString());

            Ligne(table, "Unités louées",
                s.NombreLouees.ToString());

            Ligne(table, "Unités disponibles",
                s.NombreDisponibles.ToString());

            Ligne(table, "Unités réservées",
                s.NombreReservees.ToString());

            Ligne(table, "Unités en travaux",
                s.NombreEnTravaux.ToString());

            Ligne(table, "Unités sans historique contractuel",
                s.NombreSansHistorique.ToString());

            Ligne(table, "Contrats actifs",
                s.NombreContratsActifs.ToString());

            Ligne(table, "Contrats en attente",
                s.NombreContratsEnAttente.ToString());

            Ligne(table, "Contrats expirés",
                s.NombreContratsExpires.ToString());

            Ligne(table, "Contrats résiliés",
                s.NombreContratsResilies.ToString());

            Ligne(table, "Taux d'occupation",
                Pourcentage(s.TauxOccupation));
        });
    }

    // =========================================================
    // 2. OCCUPATION
    // =========================================================

    private static void TableauOccupation(
        IContainer container,
        SynthesePatrimoineDto s)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                CelluleEntete(header.Cell(), "Statut");
                CelluleEntete(header.Cell(), "Nombre");
                CelluleEntete(header.Cell(), "Part du parc");
            });

            LigneTroisColonnes(
                table,
                "Louées",
                s.NombreLouees.ToString(),
                Pourcentage(CalculerPart(
                    s.NombreLouees, s.NombreUnites)));

            LigneTroisColonnes(
                table,
                "Disponibles",
                s.NombreDisponibles.ToString(),
                Pourcentage(CalculerPart(
                    s.NombreDisponibles, s.NombreUnites)));

            LigneTroisColonnes(
                table,
                "Réservées",
                s.NombreReservees.ToString(),
                Pourcentage(CalculerPart(
                    s.NombreReservees, s.NombreUnites)));

            LigneTroisColonnes(
                table,
                "En travaux",
                s.NombreEnTravaux.ToString(),
                Pourcentage(CalculerPart(
                    s.NombreEnTravaux, s.NombreUnites)));
        });
    }

    // =========================================================
    // 3. SITUATION FINANCIÈRE
    // =========================================================

    private static void TableauFinancier(
        IContainer container,
        SynthesePatrimoineDto s)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn();
            });

            Ligne(table, "Loyers contractuels mensuels",
                Argent(s.TotalLoyersMensuels));

            Ligne(table, "Charges locatives contractuelles mensuelles",
                Argent(s.TotalChargesMensuelles));

            Ligne(table, "Cautions contractuelles",
                Argent(s.TotalCautions));

            Ligne(table, "Loyers mensuels potentiels",
                Argent(s.TotalLoyersPotentiels));

            Ligne(table, "Charges mensuelles potentielles",
                Argent(s.TotalChargesPotentielles));
        });
    }

    // =========================================================
    // 4. GRAPHIQUES DU PATRIMOINE
    // =========================================================

    private static void GraphiquesPatrimoine(
        IContainer container,
        RapportPatrimoineDto rapport)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            // GRAPHIQUE 1 : RÉPARTITION DES STATUTS
            column.Item().Element(c =>
                GraphiqueRepartitionStatuts(c, rapport.Synthese));

            // GRAPHIQUE 2 : OCCUPATION PAR BIEN
            column.Item().Element(c =>
                GraphiqueOccupationBiens(c, rapport.Biens));

            // GRAPHIQUE 3 : LOYERS
            column.Item().Element(c =>
                GraphiqueComparaisonFinanciere(
                    c,
                    "Comparaison des loyers mensuels",
                    rapport.Synthese.TotalLoyersMensuels,
                    rapport.Synthese.TotalLoyersPotentiels));

            // GRAPHIQUE 4 : CHARGES
            column.Item().Element(c =>
                GraphiqueComparaisonFinanciere(
                    c,
                    "Comparaison des charges mensuelles",
                    rapport.Synthese.TotalChargesMensuelles,
                    rapport.Synthese.TotalChargesPotentielles));
        });
    }

    // ---------------------------------------------------------
    // GRAPHIQUE 1 : RÉPARTITION DES UNITÉS PAR STATUT
    // ---------------------------------------------------------
    private static void GraphiqueRepartitionStatuts(
    IContainer container,
    SynthesePatrimoineDto s)
    {
        var total = s.NombreLouees
            + s.NombreDisponibles
            + s.NombreReservees
            + s.NombreEnTravaux;

        container
            .Border(1)
            .BorderColor(GrisClair)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Répartition des unités par statut")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Bleu);

                if (total <= 0)
                {
                    column.Item()
                        .Text("Aucune unité à représenter.")
                        .Italic()
                        .FontColor(Gris);

                    return;
                }

                // Diagramme circulaire SVG
                var svg = GenererDiagrammeCirculaire(
                    s.NombreLouees,
                    s.NombreDisponibles,
                    s.NombreReservees,
                    s.NombreEnTravaux);

                column.Item()
                    .AlignCenter()
                    .Height(180)
                    .Svg(svg);

                // Légende
                column.Item().Row(row =>
                {
                    Legende(row, BleuClair, "Louées", s.NombreLouees);
                    Legende(row, Vert, "Disponibles", s.NombreDisponibles);
                    Legende(row, Orange, "Réservées", s.NombreReservees);
                    Legende(row, Rouge, "En travaux", s.NombreEnTravaux);
                });

                column.Item()
                    .AlignRight()
                    .Text($"Total : {total} unité(s)")
                    .FontSize(8)
                    .FontColor(Gris);
            });
    }

    private static string GenererDiagrammeCirculaire(
    int louees,
    int disponibles,
    int reservees,
    int enTravaux)
    {
        var total = louees + disponibles + reservees + enTravaux;

        if (total <= 0)
            return string.Empty;

        var donnees = new[]
        {
        (Valeur: louees, Couleur: BleuClair),
        (Valeur: disponibles, Couleur: Vert),
        (Valeur: reservees, Couleur: Orange),
        (Valeur: enTravaux, Couleur: Rouge)
    };

        const double centreX = 150;
        const double centreY = 100;
        const double rayon = 75;
        const double rayonInterieur = 43;

        var svg = new StringBuilder();

        svg.Append("""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="300"
             height="200"
             viewBox="0 0 300 200">
        """);

        double angleDepart = -90;

        foreach (var item in donnees)
        {
            if (item.Valeur <= 0)
                continue;

            var angle = (double)item.Valeur / total * 360;
            var angleFin = angleDepart + angle;

            var debutExterieur = PointCercle(
                centreX, centreY, rayon, angleDepart);

            var finExterieur = PointCercle(
                centreX, centreY, rayon, angleFin);

            var debutInterieur = PointCercle(
                centreX, centreY, rayonInterieur, angleDepart);

            var finInterieur = PointCercle(
                centreX, centreY, rayonInterieur, angleFin);

            var grandArc = angle > 180 ? 1 : 0;

            svg.Append($"""
            <path d="
                M {debutExterieur.X.ToString("F2", CultureInfo.InvariantCulture)}
                  {debutExterieur.Y.ToString("F2", CultureInfo.InvariantCulture)}
                A {rayon} {rayon} 0 {grandArc} 1
                  {finExterieur.X.ToString("F2", CultureInfo.InvariantCulture)}
                  {finExterieur.Y.ToString("F2", CultureInfo.InvariantCulture)}
                L {finInterieur.X.ToString("F2", CultureInfo.InvariantCulture)}
                  {finInterieur.Y.ToString("F2", CultureInfo.InvariantCulture)}
                A {rayonInterieur} {rayonInterieur} 0 {grandArc} 0
                  {debutInterieur.X.ToString("F2", CultureInfo.InvariantCulture)}
                  {debutInterieur.Y.ToString("F2", CultureInfo.InvariantCulture)}
                Z"
                fill="{item.Couleur}" />
            """);

            angleDepart = angleFin;
        }

        // Total au centre du diagramme
        svg.Append($"""
        <text x="{centreX}"
              y="{centreY - 3}"
              text-anchor="middle"
              font-size="19"
              font-weight="bold"
              fill="{Bleu}">
            {total}
        </text>
        <text x="{centreX}"
              y="{centreY + 14}"
              text-anchor="middle"
              font-size="9"
              fill="{Gris}">
            Unités
        </text>
        </svg>
        """);

        return svg.ToString();
    }

    private static (double X, double Y) PointCercle(
    double centreX,
    double centreY,
    double rayon,
    double angleDegres)
    {
        var angleRadians = angleDegres * Math.PI / 180;

        return (
            centreX + rayon * Math.Cos(angleRadians),
            centreY + rayon * Math.Sin(angleRadians)
        );
    }

    private static void AjouterSegment(
        RowDescriptor row,
        int valeur,
        int total,
        string couleur)
    {
        if (valeur <= 0 || total <= 0)
            return;

        row.RelativeItem((float)valeur)
            .Background(couleur)
            .AlignCenter()
            .AlignMiddle()
            .Text(valeur.ToString())
            .FontSize(8)
            .Bold()
            .FontColor("#FFFFFF");
    }

    private static void Legende(
        RowDescriptor row,
        string couleur,
        string libelle,
        int valeur)
    {
        row.RelativeItem()
            .Row(item =>
            {
                item.ConstantItem(9)
                    .Height(9)
                    .Background(couleur);

                item.RelativeItem()
                    .PaddingLeft(3)
                    .Text($"{libelle} ({valeur})")
                    .FontSize(7)
                    .FontColor(Gris);
            });
    }

    // ---------------------------------------------------------
    // GRAPHIQUE 2 : TAUX D'OCCUPATION PAR BIEN
    // ---------------------------------------------------------

    private static void GraphiqueOccupationBiens(
        IContainer container,
        List<BienPatrimoineDto> biens)
    {
        container
            .Border(1)
            .BorderColor(GrisClair)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text("Taux d'occupation par immeuble")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Bleu);

                if (biens.Count == 0)
                {
                    column.Item()
                        .Text("Aucun bien immobilier à représenter.")
                        .Italic()
                        .FontColor(Gris);

                    return;
                }

                foreach (var bien in biens)
                {
                    var taux = Math.Clamp(
                        bien.TauxOccupation, 0m, 100m);

                    column.Item().Row(row =>
                    {
                        row.ConstantItem(105)
                            .AlignMiddle()
                            .Text(bien.Nom)
                            .FontSize(8)
                            .Bold();

                        row.RelativeItem()
                            .AlignMiddle()
                            .Element(c =>
                                BarreHorizontale(c, taux, 100, BleuClair));

                        row.ConstantItem(48)
                            .AlignRight()
                            .AlignMiddle()
                            .Text(Pourcentage(bien.TauxOccupation))
                            .FontSize(8)
                            .Bold();
                    });
                }
            });
    }

    // ---------------------------------------------------------
    // GRAPHIQUES 3 ET 4 : COMPARAISON FINANCIÈRE
    // ---------------------------------------------------------

    private static void GraphiqueComparaisonFinanciere(
        IContainer container,
        string titre,
        decimal montantActuel,
        decimal montantPotentiel)
    {
        var maximum = Math.Max(montantActuel, montantPotentiel);

        container
            .Border(1)
            .BorderColor(GrisClair)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(8);

                column.Item()
                    .Text(titre)
                    .Bold()
                    .FontSize(10)
                    .FontColor(Bleu);

                if (maximum <= 0)
                {
                    column.Item()
                        .Text("Aucune donnée financière à représenter.")
                        .Italic()
                        .FontColor(Gris);

                    return;
                }

                // Montant contractuel
                column.Item().Row(row =>
                {
                    row.ConstantItem(85)
                        .AlignMiddle()
                        .Text("Contractuel")
                        .FontSize(8);

                    row.RelativeItem()
                        .AlignMiddle()
                        .Element(c =>
                            BarreHorizontale(
                                c, montantActuel, maximum, BleuClair));

                    row.ConstantItem(105)
                        .AlignRight()
                        .AlignMiddle()
                        .Text(Argent(montantActuel))
                        .FontSize(8)
                        .Bold();
                });

                // Montant potentiel
                column.Item().Row(row =>
                {
                    row.ConstantItem(85)
                        .AlignMiddle()
                        .Text("Potentiel")
                        .FontSize(8);

                    row.RelativeItem()
                        .AlignMiddle()
                        .Element(c =>
                            BarreHorizontale(
                                c, montantPotentiel, maximum, Vert));

                    row.ConstantItem(105)
                        .AlignRight()
                        .AlignMiddle()
                        .Text(Argent(montantPotentiel))
                        .FontSize(8)
                        .Bold();
                });
            });
    }

    // ---------------------------------------------------------
    // BARRE HORIZONTALE RÉUTILISABLE
    // ---------------------------------------------------------

    private static void BarreHorizontale(
        IContainer container,
        decimal valeur,
        decimal maximum,
        string couleur)
    {
        if (maximum <= 0)
        {
            container
                .Height(11)
                .Background(GrisClair);

            return;
        }

        var valeurPositive = Math.Clamp(valeur, 0m, maximum);
        var reste = maximum - valeurPositive;

        container
            .Height(11)
            .Background(GrisClair)
            .Row(row =>
            {
                if (valeurPositive > 0)
                {
                    row.RelativeItem((float)valeurPositive)
                        .Background(couleur);
                }

                if (reste > 0)
                {
                    row.RelativeItem((float)reste);
                }
            });
    }

    // =========================================================
    // 5. CONTRATS ARRIVANT À EXPIRATION
    // =========================================================

    private static List<(string Bien, string Unite, ContratPatrimoineDto Contrat)>
        ExtraireContratsExpiration(RapportPatrimoineDto rapport)
    {
        return rapport.Biens
            .SelectMany(bien => bien.Unites
                .Where(unite => unite.ContratActif != null)
                .Select(unite => (
                    Bien: bien.Nom,
                    Unite: unite.Reference,
                    Contrat: unite.ContratActif!)))
            .Where(x =>
                x.Contrat.NombreJoursAvantExpiration.HasValue
                && x.Contrat.NombreJoursAvantExpiration.Value >= 0
                && x.Contrat.NombreJoursAvantExpiration.Value <= 90)
            .OrderBy(x => x.Contrat.NombreJoursAvantExpiration)
            .ToList();
    }

    private static void TableauExpirations(
        IContainer container,
        List<(string Bien, string Unite, ContratPatrimoineDto Contrat)> contrats)
    {
        if (contrats.Count == 0)
        {
            container.Text(
                    "Aucun contrat actif n'arrive à expiration dans les 90 prochains jours.")
                .Italic()
                .FontColor(Gris);

            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(0.8f);
            });

            table.Header(header =>
            {
                CelluleEntete(header.Cell(), "Bien");
                CelluleEntete(header.Cell(), "Unité");
                CelluleEntete(header.Cell(), "Locataire");
                CelluleEntete(header.Cell(), "Fin du contrat");
                CelluleEntete(header.Cell(), "Jours");
            });

            foreach (var item in contrats)
            {
                Cellule(table.Cell(), item.Bien);
                Cellule(table.Cell(), item.Unite);
                Cellule(table.Cell(), item.Contrat.LocataireNomComplet);
                Cellule(table.Cell(), DateOptionnelle(
                    item.Contrat.DateFin));
                Cellule(table.Cell(),
                    item.Contrat.NombreJoursAvantExpiration?.ToString() ?? "-");
            }
        });
    }

    // =========================================================
    // 6. DÉTAIL D'UN BIEN
    // =========================================================

    private static void TableauBien(
        IContainer container,
        BienPatrimoineDto bien)
    {
        container
            .Border(1)
            .BorderColor("#CBD5E1")
            .Padding(9)
            .Column(column =>
            {
                column.Spacing(7);

                column.Item()
                    .Background("#EFF6FF")
                    .Padding(7)
                    .Column(header =>
                    {
                        header.Item()
                            .Text($"{bien.Nom} ({bien.Reference})")
                            .FontSize(12)
                            .Bold()
                            .FontColor(Bleu);

                        header.Item()
                            .Text($"{bien.Type} | {bien.Adresse}, {bien.Quartier}, {bien.Ville}")
                            .FontSize(8)
                            .FontColor(Gris);
                    });

                column.Item().Element(c =>
                    TableauIndicateursBien(c, bien));

                column.Item()
                    .Text($"Unités locatives ({bien.NombreUnites})")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Bleu);

                if (bien.Unites.Count == 0)
                {
                    column.Item()
                        .Text("Aucune unité locative enregistrée.")
                        .Italic()
                        .FontColor(Gris);
                }
                else
                {
                    foreach (var unite in bien.Unites)
                    {
                        column.Item().Element(c =>
                            TableauUnite(c, unite));
                    }
                }
            });
    }

    private static void TableauIndicateursBien(
        IContainer container,
        BienPatrimoineDto bien)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            Ligne(table, "Superficie du bien",
                $"{Nombre(bien.Superficie)} m²");

            Ligne(table, "Unités louées",
                bien.NombreLouees.ToString());

            Ligne(table, "Unités disponibles",
                bien.NombreDisponibles.ToString());

            Ligne(table, "Unités réservées",
                bien.NombreReservees.ToString());

            Ligne(table, "Unités en travaux",
                bien.NombreEnTravaux.ToString());

            Ligne(table, "Taux d'occupation",
                Pourcentage(bien.TauxOccupation));

            Ligne(table, "Loyers contractuels mensuels",
                Argent(bien.TotalLoyersMensuels));

            Ligne(table, "Charges contractuelles mensuelles",
                Argent(bien.TotalChargesMensuelles));

            Ligne(table, "Cautions",
                Argent(bien.TotalCautions));

            Ligne(table, "Loyers potentiels mensuels",
                Argent(bien.TotalLoyersPotentiels));

            Ligne(table, "Charges potentielles mensuelles",
                Argent(bien.TotalChargesPotentielles));
        });
    }

    // =========================================================
    // DÉTAIL D'UNE UNITÉ
    // =========================================================

    private static void TableauUnite(
        IContainer container,
        UnitePatrimoineDto unite)
    {
        container
            .BorderBottom(1)
            .BorderColor(GrisClair)
            .PaddingVertical(7)
            .Column(column =>
            {
                column.Spacing(5);

                column.Item().Row(row =>
                {
                    row.RelativeItem()
                        .Text($"{unite.Reference} | {unite.TypeUnite}")
                        .Bold()
                        .FontSize(9);

                    row.ConstantItem(110)
                        .AlignRight()
                        .Text(unite.LibelleStatut)
                        .Bold()
                        .FontColor(CouleurStatut(unite.Statut));
                });

                column.Item().Element(c =>
                    TableauCaracteristiquesUnite(c, unite));

                if (unite.AUnContratEnAttente)
                {
                    column.Item()
                        .Text("Attention : un contrat est en attente.")
                        .FontColor(Orange)
                        .Bold()
                        .FontSize(8);
                }

                if (unite.ContratActif != null)
                {
                    column.Item()
                        .Text("CONTRAT ACTIF")
                        .Bold()
                        .FontColor(Vert)
                        .FontSize(8);

                    column.Item().Element(c =>
                        TableauContrat(c, unite.ContratActif));
                }
                else if (unite.DernierContratInactif != null)
                {
                    column.Item()
                        .Text("DERNIER CONTRAT INACTIF")
                        .Bold()
                        .FontColor(Gris)
                        .FontSize(8);

                    column.Item().Element(c =>
                        TableauContrat(c, unite.DernierContratInactif));
                }
                else
                {
                    column.Item()
                        .Text("Aucun contrat enregistré.")
                        .Italic()
                        .FontColor(Gris)
                        .FontSize(8);
                }

                if (unite.NombreJoursVacance.HasValue)
                {
                    column.Item()
                        .Text($"Durée de vacance : {unite.NombreJoursVacance.Value} jour(s)")
                        .FontSize(8)
                        .FontColor(Gris);
                }

                if (unite.Statut == 1 && unite.ContratActif == null)
                {
                    column.Item()
                        .Text($"Loyer potentiel : {Argent(unite.LoyerPotentiel)} / mois")
                        .FontSize(8);

                    column.Item()
                        .Text($"Charges potentielles : {Argent(unite.ChargesPotentielles)} / mois")
                        .FontSize(8);
                }
            });
    }

    private static void TableauCaracteristiquesUnite(
        IContainer container,
        UnitePatrimoineDto unite)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            Ligne(table, "Superficie",
                $"{Nombre(unite.Superficie)} m²");

            Ligne(table, "Statut",
                unite.LibelleStatut);
        });
    }

    // =========================================================
    // CONTRAT
    // =========================================================

    private static void TableauContrat(
        IContainer container,
        ContratPatrimoineDto contrat)
    {
        container
            .Background("#F8FAFC")
            .Padding(7)
            .Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(1);
                });

                Ligne(table, "Référence du contrat",
                    contrat.Reference);

                Ligne(table, "Locataire",
                    contrat.LocataireNomComplet);

                Ligne(table, "Téléphone",
                    ValeurOuTiret(contrat.LocataireTelephone));

                Ligne(table, "Date de début",
                    Date(contrat.DateDebut));

                Ligne(table, "Date de fin",
                    DateOptionnelle(contrat.DateFin));

                Ligne(table, "Date de résiliation",
                    DateOptionnelle(contrat.DateResiliation));

                Ligne(table, "Statut du contrat",
                    contrat.LibelleStatut);

                Ligne(table, "Loyer mensuel",
                    Argent(contrat.MontantLoyer));

                Ligne(table, "Charges locatives mensuelles",
                    Argent(contrat.MontantChargesLocatives));

                Ligne(table, "Caution",
                    Argent(contrat.MontantCaution));
            });
    }

    // =========================================================
    // 7. UNITÉS SANS HISTORIQUE
    // =========================================================

    private static void TableauUnitesSansHistorique(
        IContainer container,
        RapportPatrimoineDto rapport)
    {
        var unites = rapport.Biens
            .SelectMany(bien => bien.Unites
                .Where(unite =>
                    unite.ContratActif == null
                    && unite.DernierContratInactif == null
                    && !unite.AUnContratEnAttente)
                .Select(unite => new
                {
                    Bien = bien.Nom,
                    Unite = unite
                }))
            .ToList();

        if (unites.Count == 0)
        {
            container.Text(
                    "Toutes les unités possèdent un historique contractuel ou un contrat en attente.")
                .Italic()
                .FontColor(Gris);

            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            table.Header(header =>
            {
                CelluleEntete(header.Cell(), "Bien");
                CelluleEntete(header.Cell(), "Unité");
                CelluleEntete(header.Cell(), "Statut");
                CelluleEntete(header.Cell(), "Loyer potentiel");
            });

            foreach (var item in unites)
            {
                Cellule(table.Cell(), item.Bien);
                Cellule(table.Cell(), item.Unite.Reference);
                Cellule(table.Cell(), item.Unite.LibelleStatut);
                Cellule(table.Cell(),
                    Argent(item.Unite.LoyerPotentiel));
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
            .Background(Bleu)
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
            .BorderColor(GrisClair)
            .Padding(5);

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

    private static string DateOptionnelle(DateTime? date)
        => date.HasValue ? Date(date.Value) : "-";

    private static string Argent(decimal montant)
        => $"{montant.ToString("N0", CultureFr)} FCFA";

    private static string Pourcentage(decimal valeur)
        => $"{valeur.ToString("N1", CultureFr)} %";

    private static string Nombre(decimal valeur)
        => valeur.ToString("N2", CultureFr);

    private static string ValeurOuTiret(string? valeur)
        => string.IsNullOrWhiteSpace(valeur) ? "-" : valeur;

    private static decimal CalculerPart(int nombre, int total)
        => total <= 0 ? 0 : (decimal)nombre / total * 100;

    private static string CouleurStatut(int statut)
    {
        return statut switch
        {
            1 => Vert,       // Disponible
            2 => BleuClair,  // Louée
            3 => Orange,     // Réservée
            4 => Rouge,      // En travaux
            _ => Gris
        };
    }
}
