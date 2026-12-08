using MarionGI.Application.Dtos.Rapports;
using MarionGI.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using System.Net;
using System.Text;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportEncaissementRecouvrementPdfBuilder
{
    private const string Vert = "#1F6F54";
    private const string VertClair = "#E8F3EE";
    private const string GrisClair = "#F3F5F4";
    private const string Rouge = "#C0392B";
    private const string Orange = "#D68910";

    private static readonly CultureInfo Culture =
        CultureInfo.GetCultureInfo("fr-FR");

    public static byte[] Generer(
        RapportEncaissementRecouvrementDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(25);

                page.PageColor(Colors.White);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Arial").FontSize(8));

                page.Header().Element(
                    header => ConstruireEntete(header, rapport));

                page.Content()
                    .PaddingVertical(12)
                    .Column(col =>
                    {
                        col.Spacing(12);

                        ConstruireTitre(col, rapport);

                        ConstruireSynthese(col, rapport.Synthese);

                        ConstruireRecouvrementParBien(col, rapport.Biens);

                        ConstruireGraphiquesRecouvrement(col, rapport);

                        ConstruireEvolutionMensuelle(
                            col,
                            rapport.EvolutionMensuelle);

                        ConstruireDetailEcheances(
                            col,
                            rapport.Echeances);
                    });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("MarionGI — Rapport des encaissements et du recouvrement")
                        .FontSize(7)
                        .FontColor(Colors.Grey.Darken1);

                    text.Span("     |     Page ")
                        .FontSize(7);

                    text.CurrentPageNumber();

                    text.Span(" / ").FontSize(7);

                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static string GenererGraphiqueStatuts(
    SyntheseRecouvrementDto synthese)
    {
        var valeurs = new[]
        {
        synthese.NombreEcheancesReglees,
        synthese.NombreEcheancesPartiellementReglees,
        synthese.NombreEcheancesImpayees
    };

        var libelles = new[]
        {
        "Réglées",
        "Partiellement réglées",
        "Impayées"
    };

        var couleurs = new[]
        {
        "#16a34a",
        "#f59e0b",
        "#ef4444"
    };

        var total = valeurs.Sum();

        var svg = new StringBuilder();

        svg.Append("""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="760" height="190"
             viewBox="0 0 760 190">
        """);

        if (total == 0)
        {
            svg.Append("""
            <circle cx="125" cy="90" r="65"
                    fill="#E5EAE7"/>
            <text x="125" y="95"
                  text-anchor="middle"
                  font-size="12"
                  fill="#666">Aucune donnée</text>
            """);
        }
        else
        {
            double angleDepart = -90;
            const double rayon = 70;
            const double centreX = 125;
            const double centreY = 90;

            for (int i = 0; i < valeurs.Length; i++)
            {
                if (valeurs[i] <= 0)
                    continue;

                var angle = valeurs[i] / (double)total * 360;

                var angleFin = angleDepart + angle;

                var debutX = centreX +
                    rayon * Math.Cos(angleDepart * Math.PI / 180);

                var debutY = centreY +
                    rayon * Math.Sin(angleDepart * Math.PI / 180);

                var finX = centreX +
                    rayon * Math.Cos(angleFin * Math.PI / 180);

                var finY = centreY +
                    rayon * Math.Sin(angleFin * Math.PI / 180);

                var grandArc = angle > 180 ? 1 : 0;

                svg.Append(FormattableString.Invariant($"""
                <path d="M {centreX} {centreY}
                         L {debutX:F2} {debutY:F2}
                         A {rayon} {rayon} 0 {grandArc} 1
                           {finX:F2} {finY:F2} Z"
                      fill="{couleurs[i]}"/>
                """));

                angleDepart = angleFin;
            }
        }

        for (int i = 0; i < libelles.Length; i++)
        {
            var y = 48 + i * 43;

            svg.Append(FormattableString.Invariant($"""
            <rect x="260" y="{y - 12}"
                  width="16" height="16"
                  rx="3" fill="{couleurs[i]}"/>

            <text x="287" y="{y}"
                  font-size="13"
                  fill="#333">
                {WebUtility.HtmlEncode(libelles[i])}
                : {valeurs[i]}
            </text>
            """));
        }

        svg.Append("</svg>");

        return svg.ToString();
    }


    // =========================================================
    // GRAPHIQUES DU RAPPORT DE RECOUVREMENT
    // =========================================================

    private static void ConstruireGraphiquesRecouvrement(
        ColumnDescriptor col,
        RapportEncaissementRecouvrementDto rapport)
    {
        AjouterTitre(col, "3. Analyse graphique du recouvrement");

        // 1. Répartition des échéances

        col.Item()
            .Border(1)
            .BorderColor("#DDE5E1")
            .Padding(10)
            .Column(section =>
            {
                section.Item()
                    .Text("Répartition des échéances")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Vert);

                section.Item()
                    .Height(190)
                    .Svg(GenererGraphiqueStatuts(rapport.Synthese));
            });

        // 2. Évolution mensuelle

        col.Item()
            .Border(1)
            .BorderColor("#DDE5E1")
            .Padding(10)
            .Column(section =>
            {
                section.Item()
                    .Text("Évolution mensuelle des montants")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Vert);

                section.Item()
                    .Height(230)
                    .Svg(GenererGraphiqueEvolution(
                        rapport.EvolutionMensuelle));
            });

        // 3. Taux par bien

        col.Item()
            .Border(1)
            .BorderColor("#DDE5E1")
            .Padding(10)
            .Column(section =>
            {
                section.Item()
                    .Text("Taux de recouvrement par bien")
                    .Bold()
                    .FontSize(10)
                    .FontColor(Vert);

                section.Item()
                    .Height(Math.Max(
                        140,
                        rapport.Biens.Count * 35 + 45))
                    .Svg(GenererGraphiqueBiens(rapport.Biens));
            });
    }

    private static string GenererGraphiqueEvolution(
    List<EvolutionRecouvrementMensuelDto> evolution)
    {
        const int largeur = 760;
        const int hauteur = 230;

        const int margeGauche = 65;
        const int margeDroite = 20;
        const int margeHaut = 20;
        const int margeBas = 55;

        var zoneLargeur = largeur - margeGauche - margeDroite;
        var zoneHauteur = hauteur - margeHaut - margeBas;

        var maximum = evolution.Count == 0
            ? 0m
            : evolution.Max(x => Math.Max(
                x.TotalExigible,
                x.TotalEncaisse));

        if (maximum <= 0)
            maximum = 1;

        var svg = new StringBuilder();

        svg.Append("""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="760" height="230"
             viewBox="0 0 760 230">
        """);

        // Axes

        svg.Append(FormattableString.Invariant($"""
        <line x1="{margeGauche}" y1="{margeHaut}"
              x2="{margeGauche}" y2="{margeHaut + zoneHauteur}"
              stroke="#999"/>

        <line x1="{margeGauche}"
              y1="{margeHaut + zoneHauteur}"
              x2="{largeur - margeDroite}"
              y2="{margeHaut + zoneHauteur}"
              stroke="#999"/>
        """));

        if (evolution.Count == 0)
        {
            svg.Append("""
            <text x="380" y="110"
                  text-anchor="middle"
                  font-size="13"
                  fill="#666">Aucune donnée disponible</text>
            """);
        }
        else
        {
            var largeurGroupe = zoneLargeur /
                (double)evolution.Count;

            var largeurBarre = Math.Min(
                22,
                largeurGroupe * 0.30);

            for (int i = 0; i < evolution.Count; i++)
            {
                var mois = evolution[i];

                var centreX = margeGauche +
                    largeurGroupe * (i + 0.5);

                var hauteurExigible =
                    (double)(mois.TotalExigible / maximum) *
                    zoneHauteur;

                var hauteurEncaisse =
                    (double)(mois.TotalEncaisse / maximum) *
                    zoneHauteur;

                var yExigible =
                    margeHaut + zoneHauteur - hauteurExigible;

                var yEncaisse =
                    margeHaut + zoneHauteur - hauteurEncaisse;

                svg.Append(FormattableString.Invariant($"""
                <rect x="{centreX - largeurBarre - 2:F2}"
                      y="{yExigible:F2}"
                      width="{largeurBarre:F2}"
                      height="{hauteurExigible:F2}"
                      rx="3"
                      fill="#3b82f6"/>

                <rect x="{centreX + 2:F2}"
                      y="{yEncaisse:F2}"
                      width="{largeurBarre:F2}"
                      height="{hauteurEncaisse:F2}"
                      rx="3"
                      fill="#16a34a"/>

                <text x="{centreX:F2}"
                      y="{margeHaut + zoneHauteur + 20}"
                      text-anchor="middle"
                      font-size="10"
                      fill="#333">
                    {WebUtility.HtmlEncode(mois.Libelle)}
                </text>
                """));
            }
        }

        // Légende

        svg.Append("""
        <rect x="245" y="207" width="11" height="11"
              fill="#3b82f6"/>
        <text x="262" y="217" font-size="10"
              fill="#333">Montant exigible</text>

        <rect x="405" y="207" width="11" height="11"
              fill="#16a34a"/>
        <text x="422" y="217" font-size="10"
              fill="#333">Montant encaissé</text>
        """);

        svg.Append("</svg>");

        return svg.ToString();
    }

    private static string GenererGraphiqueBiens(
    List<RecouvrementBienDto> biens)
    {
        var hauteur = Math.Max(140, biens.Count * 35 + 45);

        var svg = new StringBuilder();

        svg.Append(FormattableString.Invariant($"""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="760" height="{hauteur}"
             viewBox="0 0 760 {hauteur}">
        """));

        if (biens.Count == 0)
        {
            svg.Append("""
            <text x="380" y="70"
                  text-anchor="middle"
                  font-size="13"
                  fill="#666">Aucune donnée disponible</text>
            """);
        }
        else
        {
            const int xBarre = 320;
            const int largeurMax = 340;

            for (int i = 0; i < biens.Count; i++)
            {
                var bien = biens[i];

                var taux = Math.Clamp(
                    bien.TauxRecouvrement,
                    0m,
                    100m);

                var y = 25 + i * 35;

                var largeur = (double)taux / 100 * largeurMax;

                var nom = WebUtility.HtmlEncode(
                    $"{bien.ReferenceBien} - {bien.NomBien}");

                svg.Append(FormattableString.Invariant($"""
                <text x="10" y="{y + 14}"
                      font-size="11"
                      fill="#333">
                    {nom}
                </text>

                <rect x="{xBarre}" y="{y}"
                      width="{largeurMax}" height="19"
                      rx="4" fill="#E5EAE7"/>

                <rect x="{xBarre}" y="{y}"
                      width="{largeur:F2}" height="19"
                      rx="4" fill="#0d9488"/>

                <text x="{xBarre + largeurMax + 10}"
                      y="{y + 14}"
                      font-size="11"
                      font-weight="bold"
                      fill="#0d9488">
                    {taux.ToString("N1", Culture)} %
                </text>
                """));
            }
        }

        svg.Append("</svg>");

        return svg.ToString();
    }

    // =========================================================
    // EN-TÊTE
    // =========================================================

    private static void ConstruireEntete(
        IContainer container,
        RapportEncaissementRecouvrementDto rapport)
    {
        container.Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Column(info =>
                {
                    info.Item()
                        .Text("MarionGI")
                        .Bold()
                        .FontSize(17)
                        .FontColor(Vert);

                    info.Item()
                        .Text("Gestion immobilière")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken1);
                });

                row.RelativeItem().AlignRight().Column(info =>
                {
                    info.Item()
                        .Text("RAPPORT FINANCIER")
                        .Bold()
                        .FontSize(10)
                        .FontColor(Vert);

                    info.Item()
                        .Text(
                            $"Généré le : {rapport.DateGeneration:dd/MM/yyyy HH:mm}")
                        .FontSize(8);
                });
            });

            col.Item()
                .PaddingTop(7)
                .LineHorizontal(1)
                .LineColor(Vert);
        });
    }

    // =========================================================
    // TITRE ET PÉRIODE
    // =========================================================

    private static void ConstruireTitre(
        ColumnDescriptor col,
        RapportEncaissementRecouvrementDto rapport)
    {
        col.Item().Column(section =>
        {
            section.Item()
                .Text("Rapport des encaissements et du recouvrement")
                .Bold()
                .FontSize(15)
                .FontColor(Vert);

            section.Item()
                .PaddingTop(4)
                .Text(
                    $"Période : {rapport.DateDebut:dd/MM/yyyy} au {rapport.DateFin:dd/MM/yyyy}")
                .FontSize(9)
                .FontColor(Colors.Grey.Darken2);
        });
    }

    // =========================================================
    // SYNTHÈSE
    // =========================================================

    private static void ConstruireSynthese(
        ColumnDescriptor col,
        SyntheseRecouvrementDto synthese)
    {
        AjouterTitre(col, "1. Synthèse générale");

        col.Item().Row(row =>
        {
            row.Spacing(7);

            CarteIndicateur(
                row.RelativeItem(),
                "Total exigible",
                synthese.TotalExigible,
                Vert);

            CarteIndicateur(
                row.RelativeItem(),
                "Total encaissé",
                synthese.TotalEncaisse,
                "#2874A6");

            CarteIndicateur(
                row.RelativeItem(),
                "Reste à recouvrer",
                synthese.TotalResteARecouvrer,
                Orange);

            CarteIndicateur(
                row.RelativeItem(),
                "Montant en retard",
                synthese.TotalEnRetard,
                Rouge);
        });

        col.Item().Row(row =>
        {
            row.Spacing(7);

            CarteNombre(
                row.RelativeItem(),
                "Échéances",
                synthese.NombreEcheances);

            CarteNombre(
                row.RelativeItem(),
                "Réglées",
                synthese.NombreEcheancesReglees);

            CarteNombre(
                row.RelativeItem(),
                "Partiellement réglées",
                synthese.NombreEcheancesPartiellementReglees);

            CarteNombre(
                row.RelativeItem(),
                "Impayées",
                synthese.NombreEcheancesImpayees);

            CarteNombre(
                row.RelativeItem(),
                "En retard",
                synthese.NombreEcheancesEnRetard);
        });

        col.Item()
            .Background(VertClair)
            .Padding(9)
            .Row(row =>
            {
                row.RelativeItem().Column(info =>
                {
                    info.Item()
                        .Text("TAUX DE RECOUVREMENT")
                        .Bold()
                        .FontSize(8)
                        .FontColor(Vert);

                    info.Item()
                        .PaddingTop(3)
                        .Text(
                            $"{synthese.TauxRecouvrement:N2} %")
                        .Bold()
                        .FontSize(18)
                        .FontColor(Vert);
                });

                row.RelativeItem().AlignRight().Column(info =>
                {
                    info.Item()
                        .Text("Loyers encaissés")
                        .FontSize(8);

                    info.Item()
                        .Text(Montant(synthese.TotalLoyersEncaisses))
                        .Bold();

                    info.Item()
                        .PaddingTop(3)
                        .Text("Charges encaissées")
                        .FontSize(8);

                    info.Item()
                        .Text(Montant(synthese.TotalChargesEncaissees))
                        .Bold();
                });

                row.RelativeItem().AlignRight().Column(info =>
                {
                    info.Item()
                        .Text("Loyers exigibles")
                        .FontSize(8);

                    info.Item()
                        .Text(Montant(synthese.TotalLoyersExigibles))
                        .Bold();

                    info.Item()
                        .PaddingTop(3)
                        .Text("Charges exigibles")
                        .FontSize(8);

                    info.Item()
                        .Text(Montant(synthese.TotalChargesExigibles))
                        .Bold();
                });
            });
    }

    // =========================================================
    // CARTE INDICATEUR FINANCIER
    // =========================================================

    private static void CarteIndicateur(
        IContainer container,
        string titre,
        decimal montant,
        string couleur)
    {
        container
            .Border(1)
            .BorderColor("#DDE5E1")
            .Background(Colors.White)
            .Padding(9)
            .Column(col =>
            {
                col.Item()
                    .Text(titre)
                    .FontSize(8)
                    .FontColor(Colors.Grey.Darken2);

                col.Item()
                    .PaddingTop(5)
                    .Text(Montant(montant))
                    .Bold()
                    .FontSize(12)
                    .FontColor(couleur);
            });
    }

    // =========================================================
    // CARTE NOMBRE
    // =========================================================

    private static void CarteNombre(
        IContainer container,
        string titre,
        int nombre)
    {
        container
            .Background(GrisClair)
            .Padding(8)
            .Column(col =>
            {
                col.Item()
                    .Text(titre)
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken2);

                col.Item()
                    .PaddingTop(3)
                    .Text(nombre.ToString(Culture))
                    .Bold()
                    .FontSize(14)
                    .FontColor(Vert);
            });
    }

    // =========================================================
    // RECOUVREMENT PAR BIEN
    // =========================================================

    private static void ConstruireRecouvrementParBien(
        ColumnDescriptor col,
        List<RecouvrementBienDto> biens)
    {
        AjouterTitre(col, "2. Recouvrement par bien immobilier");

        if (biens.Count == 0)
        {
            AfficherAucuneDonnee(col);
            return;
        }

        col.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2);
                columns.RelativeColumn(2);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
                columns.RelativeColumn(1);
            });

            Entete(table, "Référence");
            Entete(table, "Bien immobilier");
            Entete(table, "Échéances");
            Entete(table, "Exigible");
            Entete(table, "Encaissé");
            Entete(table, "Reste");
            Entete(table, "Taux");
            Entete(table, "Retards");

            foreach (var bien in biens)
            {
                Cellule(table, bien.ReferenceBien);
                Cellule(table, bien.NomBien);
                Cellule(table, bien.NombreEcheances.ToString(Culture));
                Cellule(table, Montant(bien.TotalExigible));
                Cellule(table, Montant(bien.TotalEncaisse));
                Cellule(table, Montant(bien.ResteARecouvrer));
                Cellule(table, $"{bien.TauxRecouvrement:N2} %");
                Cellule(table, bien.NombreEcheancesEnRetard.ToString(Culture));
            }
        });
    }

    // =========================================================
    // ÉVOLUTION MENSUELLE
    // =========================================================

    private static void ConstruireEvolutionMensuelle(
        ColumnDescriptor col,
        List<EvolutionRecouvrementMensuelDto> evolution)
    {
        AjouterTitre(col, "3. Évolution mensuelle du recouvrement");

        if (evolution.Count == 0)
        {
            AfficherAucuneDonnee(col);
            return;
        }

        // -----------------------------------------------------
        // Graphique de progression mensuelle
        // -----------------------------------------------------

        col.Item()
            .Border(1)
            .BorderColor("#DDE5E1")
            .Padding(9)
            .Column(graphique =>
            {
                graphique.Spacing(7);

                graphique.Item()
                    .Text("Taux de recouvrement par mois")
                    .Bold()
                    .FontSize(9)
                    .FontColor(Vert);

                foreach (var mois in evolution)
                {
                    var taux = Math.Clamp(
                        mois.TauxRecouvrement,
                        0m,
                        100m);

                    graphique.Item().Row(row =>
                    {
                        row.ConstantItem(85)
                            .AlignMiddle()
                            .Text(mois.Libelle)
                            .FontSize(8);

                        row.RelativeItem()
                            .Height(13)
                            .Row(barre =>
                            {
                                if (taux > 0m)
                                {
                                    barre.RelativeItem((float)taux)
                                        .Background(Vert);
                                }

                                if (taux < 100m)
                                {
                                    barre.RelativeItem((float)(100m - taux))
                                        .Background("#E5EAE7");
                                }
                            });

                        row.ConstantItem(65)
                            .AlignRight()
                            .AlignMiddle()
                            .Text($"{taux:N1} %")
                            .Bold()
                            .FontSize(8)
                            .FontColor(Vert);
                    });
                }
            });

        // -----------------------------------------------------
        // Tableau des valeurs mensuelles
        // -----------------------------------------------------

        col.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1.5f);
                columns.RelativeColumn(1);
            });

            Entete(table, "Mois");
            Entete(table, "Exigible");
            Entete(table, "Encaissé");
            Entete(table, "Reste");
            Entete(table, "Taux");

            foreach (var mois in evolution)
            {
                Cellule(table, mois.Libelle);
                Cellule(table, Montant(mois.TotalExigible));
                Cellule(table, Montant(mois.TotalEncaisse));
                Cellule(table, Montant(mois.ResteARecouvrer));
                Cellule(table, $"{mois.TauxRecouvrement:N2} %");
            }
        });
    }

    // =========================================================
    // DÉTAIL DES ÉCHÉANCES
    // =========================================================

    private static void ConstruireDetailEcheances(
        ColumnDescriptor col,
        List<EcheanceRecouvrementDto> echeances)
    {
        AjouterTitre(col, "4. Détail des échéances");

        if (echeances.Count == 0)
        {
            AfficherAucuneDonnee(col);
            return;
        }

        col.Item().Text(
            $"{echeances.Count} échéance(s) recensée(s)")
            .FontSize(8)
            .FontColor(Colors.Grey.Darken2);

        col.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(2);
                columns.RelativeColumn(1.7f);
                columns.RelativeColumn(1.1f);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.3f);
                columns.RelativeColumn(1.1f);
            });

            Entete(table, "Période");
            Entete(table, "Locataire");
            Entete(table, "Bien / Unité");
            Entete(table, "Exigibilité");
            Entete(table, "Exigible");
            Entete(table, "Encaissé");
            Entete(table, "Reste");
            Entete(table, "Statut");
            Entete(table, "Retard");

            foreach (var echeance in echeances)
            {
                Cellule(
                    table,
                    echeance.DateDebutPeriode.ToString(
                        "MM/yyyy",
                        Culture));

                Cellule(table, echeance.NomLocataire);

                Cellule(
                    table,
                    $"{echeance.NomBien} / {echeance.ReferenceUnite}");

                Cellule(
                    table,
                    echeance.DateExigibilite.ToString(
                        "dd/MM/yyyy",
                        Culture));

                Cellule(table, Montant(echeance.TotalExigible));
                Cellule(table, Montant(echeance.TotalEncaisse));
                Cellule(table, Montant(echeance.ResteARecouvrer));

                CelluleStatut(table, echeance.Statut);

                CelluleRetard(
                    table,
                    echeance.EstEnRetard,
                    echeance.JoursRetard);
            }
        });
    }

    // =========================================================
    // STATUT ÉCHÉANCE
    // =========================================================

    private static void CelluleStatut(
        TableDescriptor table,
        StatutEcheanceRecouvrement statut)
    {
        var libelle = statut switch
        {
            StatutEcheanceRecouvrement.AVenir => "À venir",
            StatutEcheanceRecouvrement.Reglee => "Réglée",
            StatutEcheanceRecouvrement.PartiellementReglee => "Partielle",
            StatutEcheanceRecouvrement.Impayee => "Impayée",
            _ => "Inconnu"
        };

        var couleur = statut switch
        {
            StatutEcheanceRecouvrement.Reglee => Vert,
            StatutEcheanceRecouvrement.PartiellementReglee => Orange,
            StatutEcheanceRecouvrement.Impayee => Rouge,
            _ => "#2874A6"
        };

        table.Cell()
            .Border(1)
            .BorderColor("#E1E5E3")
            .Padding(4)
            .Text(libelle)
            .Bold()
            .FontSize(7)
            .FontColor(couleur);
    }

    // =========================================================
    // CELLULE RETARD
    // =========================================================

    private static void CelluleRetard(
        TableDescriptor table,
        bool estEnRetard,
        int joursRetard)
    {
        var texte = estEnRetard
            ? $"{joursRetard} j"
            : "-";

        table.Cell()
            .Border(1)
            .BorderColor("#E1E5E3")
            .Padding(4)
            .Text(texte)
            .FontSize(7)
            .Bold()
            .FontColor(estEnRetard ? Rouge : Colors.Grey.Darken1);
    }

    // =========================================================
    // TITRE DE SECTION
    // =========================================================

    private static void AjouterTitre(
        ColumnDescriptor col,
        string titre)
    {
        col.Item()
            .PaddingTop(5)
            .PaddingBottom(3)
            .Text(titre)
            .Bold()
            .FontSize(11)
            .FontColor(Vert);
    }

    // =========================================================
    // EN-TÊTE DE TABLEAU
    // =========================================================

    private static void Entete(
        TableDescriptor table,
        string texte)
    {
        table.Cell()
            .Background(VertClair)
            .Border(1)
            .BorderColor("#B8CEC4")
            .Padding(5)
            .Text(texte)
            .Bold()
            .FontSize(7)
            .FontColor(Vert);
    }

    // =========================================================
    // CELLULE DE TABLEAU
    // =========================================================

    private static void Cellule(
        TableDescriptor table,
        string texte)
    {
        table.Cell()
            .Border(1)
            .BorderColor("#E1E5E3")
            .Padding(4)
            .Text(string.IsNullOrWhiteSpace(texte) ? "-" : texte)
            .FontSize(7);
    }

    // =========================================================
    // AUCUNE DONNÉE
    // =========================================================

    private static void AfficherAucuneDonnee(
        ColumnDescriptor col)
    {
        col.Item()
            .Padding(10)
            .AlignCenter()
            .Text("Aucune donnée disponible pour cette section.")
            .Italic()
            .FontColor(Colors.Grey.Darken1);
    }

    // =========================================================
    // FORMATAGE MONÉTAIRE
    // =========================================================

    private static string Montant(decimal montant)
    {
        return montant.ToString("N0", Culture) + " FCFA";
    }
}
