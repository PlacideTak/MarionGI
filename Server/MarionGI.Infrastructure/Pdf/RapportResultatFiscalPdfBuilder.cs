using MarionGI.Application.Dtos.Rapports;
using MarionGI.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace MarionGI.Infrastructure.Pdf;

public static class RapportResultatFiscalPdfBuilder
{
    private static readonly CultureInfo CultureFr =
        CultureInfo.GetCultureInfo("fr-FR");

    private const string Bleu = "#1E3A8A";
    private const string Gris = "#64748B";
    private const string GrisFonce = "#334155";
    private const string GrisClair = "#E2E8F0";
    private const string Fond = "#F8FAFC";
    private const string Vert = "#15803D";
    private const string VertClair = "#DCFCE7";
    private const string Orange = "#D97706";
    private const string Rouge = "#DC2626";
    private const string RougeClair = "#FEE2E2";

    // ============================================================
    // GÉNÉRATION DU PDF : 3 PAGES STRUCTURÉES
    // ============================================================

    public static byte[] GenererPdf(RapportResultatFiscalDto rapport)
    {
        ArgumentNullException.ThrowIfNull(rapport);

        return Document.Create(document =>
        {
            // ====================================================
            // PAGE 1 : SYNTHÈSE ET COMPARAISON
            // ====================================================

            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Arial").FontSize(9));

                page.Header().Element(Header);
                page.Footer().Element(Footer);

                page.Content()
                    .PaddingVertical(15)
                    .Column(column =>
                    {
                        column.Spacing(7);

                        column.Item().Element(c =>
                            TitrePrincipal(c, rapport));

                        column.Item().Element(c =>
                            SectionIndicateurs(c, rapport));

                        column.Item().Element(c =>
                            SectionComparaison(c, rapport));

                        column.Item().Element(c =>
                            SectionGraphiqueResultats(c, rapport));

                        column.Item().Element(c =>
                            BlocAvantage(c, rapport));
                    });
            });

            // ====================================================
            // PAGE 2 : DÉTAIL DES SCÉNARIOS
            // ====================================================

            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Arial").FontSize(7.5f));

                page.Header().Element(Header);
                page.Footer().Element(Footer);

                page.Content()
                    .PaddingVertical(8)
                    .Column(column =>
                    {
                        // Espacement réduit pour éviter le débordement.
                        column.Spacing(6);

                        column.Item().Element(c =>
                            TitrePage(
                                c,
                                "DÉTAIL DES CALCULS FISCAUX",
                                "Analyse détaillée des deux méthodes de déduction."));

                        column.Item().Element(c =>
                            SectionDetailScenario(
                                c,
                                rapport.ScenarioForfait30,
                                "SCÉNARIO 1 — FORFAIT DE 30 %",
                                Bleu));

                        column.Item().Element(c =>
                            SectionDetailScenario(
                                c,
                                rapport.ScenarioFraisReels,
                                "SCÉNARIO 2 — FRAIS RÉELS",
                                Orange));
                    });
            });

            // ====================================================
            // PAGE 3 : SITUATION FISCALE OFFICIELLE
            // ====================================================

            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(35);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Arial").FontSize(9));

                page.Header().Element(Header);
                page.Footer().Element(Footer);

                page.Content()
                    .PaddingVertical(15)
                    .Column(column =>
                    {
                        column.Spacing(15);

                        column.Item().Element(c =>
                            TitrePage(
                                c,
                                "SITUATION FISCALE OFFICIELLE",
                                "État des déclarations et des règlements fiscaux enregistrés."));

                        column.Item().Element(c =>
                            SectionSituationOfficielle(c, rapport));

                        column.Item().Element(c =>
                            BlocSoldeFiscal(c, rapport));

                        column.Item().Element(SectionNote);
                    });
            });
        }).GeneratePdf();
    }

    // ============================================================
    // EN-TÊTE
    // ============================================================

    private static void Header(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem()
                    .Text("MarionGI")
                    .FontSize(16)
                    .Bold()
                    .FontColor(Bleu);

                row.ConstantItem(190)
                    .AlignRight()
                    .Text($"Généré le {DateTime.Now:dd/MM/yyyy HH:mm}")
                    .FontSize(8)
                    .FontColor(Gris);
            });

            column.Item()
                .PaddingTop(6)
                .BorderBottom(1)
                .BorderColor(GrisClair);
        });
    }

    // ============================================================
    // PIED DE PAGE
    // ============================================================

    private static void Footer(IContainer container)
    {
        container
            .BorderTop(1)
            .BorderColor(GrisClair)
            .PaddingTop(7)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text("MarionGI | Rapport du résultat immobilier après fiscalité")
                    .FontSize(7)
                    .FontColor(Gris);

                row.ConstantItem(100)
                    .AlignRight()
                    .Text(text =>
                    {
                        text.Span("Page ")
                            .FontSize(7)
                            .FontColor(Gris);

                        text.CurrentPageNumber()
                            .FontSize(7)
                            .FontColor(Gris);

                        text.Span(" / ")
                            .FontSize(7)
                            .FontColor(Gris);

                        text.TotalPages()
                            .FontSize(7)
                            .FontColor(Gris);
                    });
            });
    }

    // ============================================================
    // TITRES
    // ============================================================

    private static void TitrePrincipal(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        container.Column(column =>
        {
            column.Spacing(5);

            column.Item()
                .AlignCenter()
                .Text("RAPPORT DU RÉSULTAT IMMOBILIER")
                .FontSize(17)
                .Bold()
                .FontColor(Bleu);

            column.Item()
                .AlignCenter()
                .Text("APRÈS FISCALITÉ")
                .FontSize(13)
                .Bold()
                .FontColor(Bleu);

            column.Item()
                .PaddingTop(4)
                .AlignCenter()
                .Text(
                    $"Période du {rapport.DateDebut:dd/MM/yyyy} " +
                    $"au {rapport.DateFin:dd/MM/yyyy}")
                .FontSize(10)
                .SemiBold()
                .FontColor(GrisFonce);

            column.Item()
                .AlignCenter()
                .Text($"Propriétaire : {rapport.NomProprietaire}")
                .FontSize(9)
                .FontColor(Gris);
        });
    }

    private static void TitrePage(
        IContainer container,
        string titre,
        string description)
    {
        container.Column(column =>
        {
            column.Spacing(5);

            column.Item()
                .Text(titre)
                .FontSize(15)
                .Bold()
                .FontColor(Bleu);

            column.Item()
                .Text(description)
                .FontSize(8)
                .FontColor(Gris);

            column.Item()
                .PaddingTop(3)
                .BorderBottom(1.5f)
                .BorderColor(Bleu);
        });
    }

    // ============================================================
    // INDICATEURS FINANCIERS
    // ============================================================

    private static void SectionIndicateurs(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        container.Column(column =>
        {
            column.Spacing(7);

            column.Item().Element(c =>
                TitreSection(c, "SYNTHÈSE FINANCIÈRE"));

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c =>
                    CarteIndicateur(
                        c,
                        "LOYERS ENCAISSÉS",
                        Argent(rapport.TotalLoyersEncaisses),
                        Bleu));

                row.ConstantItem(7);

                row.RelativeItem().Element(c =>
                    CarteIndicateur(
                        c,
                        "CHARGES RÉELLES",
                        Argent(rapport.TotalChargesReelles),
                        Orange));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(c =>
                    CarteIndicateur(
                        c,
                        "RÉSULTAT AVANT FISCALITÉ",
                        Argent(rapport.ResultatAvantFiscalite),
                        rapport.ResultatAvantFiscalite >= 0
                            ? Vert
                            : Rouge));

                row.ConstantItem(7);

                row.RelativeItem().Element(c =>
                    CarteIndicateur(
                        c,
                        "IMPÔTS RESTANT DUS",
                        Argent(rapport.TotalImpotsRestantDus),
                        rapport.TotalImpotsRestantDus > 0
                            ? Rouge
                            : Vert));
            });
        });
    }

    private static void CarteIndicateur(
        IContainer container,
        string libelle,
        string valeur,
        string couleur)
    {
        container
            .Border(1)
            .BorderColor(GrisClair)
            .Background(Fond)
            .Padding(7)
            .Column(column =>
            {
                column.Spacing(3);

                column.Item()
                    .Text(libelle)
                    .FontSize(7)
                    .Bold()
                    .FontColor(Gris);

                column.Item()
                    .Text(valeur)
                    .FontSize(11)
                    .Bold()
                    .FontColor(couleur);
            });
    }

    // ============================================================
    // COMPARAISON DES SCÉNARIOS
    // ============================================================

    private static void SectionComparaison(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        container.Column(column =>
        {
            column.Spacing(6);

            column.Item().Element(c =>
                TitreSection(c, "COMPARAISON DES SCÉNARIOS FISCAUX"));

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2.5f);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(1.5f);
                });

                table.Header(header =>
                {
                    CelluleEntete(header.Cell(), "Indicateur");
                    CelluleEntete(header.Cell(), "Forfait 30 %");
                    CelluleEntete(header.Cell(), "Frais réels");
                });

                var index = 0;

                LigneComparaison(table, "Loyers bruts",
                    Argent(rapport.ScenarioForfait30.TotalLoyersBruts),
                    Argent(rapport.ScenarioFraisReels.TotalLoyersBruts),
                    index++);

                LigneComparaison(table, "Charges déductibles",
                    Argent(rapport.ScenarioForfait30.ChargesDeductibles),
                    Argent(rapport.ScenarioFraisReels.ChargesDeductibles),
                    index++);

                LigneComparaison(table, "Revenu net foncier",
                    Argent(rapport.ScenarioForfait30.RevenuNetFoncier),
                    Argent(rapport.ScenarioFraisReels.RevenuNetFoncier),
                    index++);

                LigneComparaison(table, "Base imposable",
                    Argent(rapport.ScenarioForfait30.BaseImposable),
                    Argent(rapport.ScenarioFraisReels.BaseImposable),
                    index++);

                LigneComparaison(table, "Impôt sur revenus fonciers",
                    Argent(rapport.ScenarioForfait30.MontantImpotRevenusFonciers),
                    Argent(rapport.ScenarioFraisReels.MontantImpotRevenusFonciers),
                    index++);

                LigneComparaison(table, "Impôt foncier",
                    Argent(rapport.ScenarioForfait30.MontantImpotProprieteFonciere),
                    Argent(rapport.ScenarioFraisReels.MontantImpotProprieteFonciere),
                    index++);

                LigneComparaison(table, "Autres impôts",
                    Argent(rapport.ScenarioForfait30.MontantAutresImpots),
                    Argent(rapport.ScenarioFraisReels.MontantAutresImpots),
                    index++);

                LigneComparaison(table, "Fiscalité totale",
                    Argent(rapport.ScenarioForfait30.TotalFiscalite),
                    Argent(rapport.ScenarioFraisReels.TotalFiscalite),
                    index++, true);

                LigneComparaison(table, "Résultat après fiscalité",
                    Argent(rapport.ScenarioForfait30.ResultatApresFiscalite),
                    Argent(rapport.ScenarioFraisReels.ResultatApresFiscalite),
                    index++, true);

                LigneComparaison(table, "Taux effectif de fiscalité",
                    Pourcentage(rapport.ScenarioForfait30.TauxEffectifFiscalite),
                    Pourcentage(rapport.ScenarioFraisReels.TauxEffectifFiscalite),
                    index++);
            });
        });
    }

    // ============================================================
    // GRAPHIQUE SVG
    // ============================================================

    private static void SectionGraphiqueResultats(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        var forfait =
            rapport.ScenarioForfait30.ResultatApresFiscalite;

        var fraisReels =
            rapport.ScenarioFraisReels.ResultatApresFiscalite;

        var svg = ConstruireGraphiqueSvg(forfait, fraisReels);

        container
            .Border(1)
            .BorderColor(GrisClair)
            .Background(Fond)
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(5);

                column.Item()
                    .Text("RÉSULTAT APRÈS FISCALITÉ")
                    .FontSize(10)
                    .Bold()
                    .FontColor(Bleu);

                column.Item()
                    .Text("Comparaison des résultats nets des deux simulations.")
                    .FontSize(8)
                    .FontColor(Gris);

                column.Item()
                    .Height(105)
                    .Svg(svg)
                    .FitArea();
            });
    }

    private static string ConstruireGraphiqueSvg(
        decimal resultatForfait,
        decimal resultatFraisReels)
    {
        const decimal AxeZero = 300m;
        const decimal LargeurMax = 180m;

        var maximum = Math.Max(
            Math.Max(
                Math.Abs(resultatForfait),
                Math.Abs(resultatFraisReels)),
            1m);

        var largeurForfait =
            Math.Abs(resultatForfait) / maximum * LargeurMax;

        var largeurReels =
            Math.Abs(resultatFraisReels) / maximum * LargeurMax;

        var xForfait = resultatForfait < 0
            ? AxeZero - largeurForfait
            : AxeZero;

        var xReels = resultatFraisReels < 0
            ? AxeZero - largeurReels
            : AxeZero;

        var couleurForfait = resultatForfait < 0
            ? Rouge
            : Vert;

        var couleurReels = resultatFraisReels < 0
            ? Rouge
            : Vert;

        string N(decimal valeur) =>
            valeur.ToString("0.##", CultureInfo.InvariantCulture);

        var valeurForfait =
            EchappementSvg(Argent(resultatForfait));

        var valeurReels =
            EchappementSvg(Argent(resultatFraisReels));

        return $"""
        <svg xmlns="http://www.w3.org/2000/svg"
             width="620"
             height="125"
             viewBox="0 0 620 125">

            <rect width="620" height="125" fill="#F8FAFC"/>

            <line x1="120" y1="12" x2="120" y2="105"
                  stroke="#E2E8F0" stroke-width="1"/>

            <line x1="{N(AxeZero)}" y1="12"
                  x2="{N(AxeZero)}" y2="105"
                  stroke="#64748B"
                  stroke-width="1.5"
                  stroke-dasharray="4,3"/>

            <line x1="480" y1="12" x2="480" y2="105"
                  stroke="#E2E8F0" stroke-width="1"/>

            <text x="10" y="39"
                  font-family="Arial"
                  font-size="11"
                  font-weight="bold"
                  fill="#334155">
                Forfait 30 %
            </text>

            <rect x="{N(xForfait)}" y="20"
                  width="{N(largeurForfait)}"
                  height="25"
                  rx="4"
                  fill="{couleurForfait}"/>

            <text x="610" y="38"
                  text-anchor="end"
                  font-family="Arial"
                  font-size="10"
                  font-weight="bold"
                  fill="{couleurForfait}">
                {valeurForfait}
            </text>

            <text x="10" y="87"
                  font-family="Arial"
                  font-size="11"
                  font-weight="bold"
                  fill="#334155">
                Frais réels
            </text>

            <rect x="{N(xReels)}" y="68"
                  width="{N(largeurReels)}"
                  height="25"
                  rx="4"
                  fill="{couleurReels}"/>

            <text x="610" y="86"
                  text-anchor="end"
                  font-family="Arial"
                  font-size="10"
                  font-weight="bold"
                  fill="{couleurReels}">
                {valeurReels}
            </text>

            <text x="{N(AxeZero)}" y="118"
                  text-anchor="middle"
                  font-family="Arial"
                  font-size="9"
                  fill="#64748B">
                0 FCFA
            </text>

        </svg>
        """;
    }

    private static string EchappementSvg(string valeur)
    {
        return valeur
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    // ============================================================
    // BLOC DU SCÉNARIO AVANTAGEUX
    // ============================================================

    private static void BlocAvantage(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        container
            .Border(1)
            .BorderColor("#BBF7D0")
            .Background("#F0FDF4")
            .Padding(10)
            .Column(column =>
            {
                column.Spacing(4);

                column.Item()
                    .Text("SCÉNARIO FISCAL LE PLUS AVANTAGEUX")
                    .FontSize(8)
                    .Bold()
                    .FontColor(Vert);

                column.Item()
                    .Text(NomMode(rapport.ModeDeductionLePlusAvantageux))
                    .FontSize(12)
                    .Bold()
                    .FontColor(Vert);

                column.Item()
                    .Text(
                        $"Écart d'impôt entre les scénarios : " +
                        $"{Argent(rapport.EcartImpotEntreScenarios)}")
                    .FontSize(9)
                    .FontColor(GrisFonce);
            });
    }

    // ============================================================
    // DÉTAIL DES SCÉNARIOS
    // ============================================================

    private static void SectionDetailScenario(
        IContainer container,
        ScenarioFiscalDto scenario,
        string titre,
        string couleur)
    {
        container.Column(column =>
        {
            // Réduction de l'espacement vertical.
            column.Spacing(3);

            column.Item()
                .BorderLeft(4)
                .BorderColor(couleur)
                .PaddingLeft(8)
                .Text(titre)
                .FontSize(10)
                .Bold()
                .FontColor(couleur);

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                });

                var index = 0;

                Ligne(table, "Loyers bruts",
                    Argent(scenario.TotalLoyersBruts), index++);

                Ligne(table, "Charges réelles déclarées",
                    Argent(scenario.ChargesReellesDeclarees), index++);

                Ligne(table, "Charges réelles admissibles",
                    Argent(scenario.ChargesReellesAdmissibles), index++);

                Ligne(table, "Charges forfaitaires",
                    Argent(scenario.ChargesForfaitaires), index++);

                Ligne(table, "Charges déductibles retenues",
                    Argent(scenario.ChargesDeductibles), index++);

                Ligne(table, "Revenu net foncier",
                    Argent(scenario.RevenuNetFoncier), index++, true);

                Ligne(table, "Base imposable",
                    Argent(scenario.BaseImposable), index++, true);

                Ligne(table, "Impôt principal",
                    Argent(scenario.MontantImpotPrincipal), index++);

                Ligne(table, "Taux CAC",
                    Pourcentage(scenario.TauxCac), index++);

                Ligne(table, "Montant CAC",
                    Argent(scenario.MontantCac), index++);

                Ligne(table, "Impôt sur revenus fonciers",
                    Argent(scenario.MontantImpotRevenusFonciers), index++);

                Ligne(table, "Impôt sur la propriété foncière",
                    Argent(scenario.MontantImpotProprieteFonciere), index++);

                Ligne(table, "Autres impôts",
                    Argent(scenario.MontantAutresImpots), index++);

                Ligne(table, "Total fiscalité",
                    Argent(scenario.TotalFiscalite), index++, true);

                Ligne(
                    table,
                    "Résultat après fiscalité",
                    Argent(scenario.ResultatApresFiscalite),
                    index++,
                    true,
                    scenario.ResultatApresFiscalite >= 0
                        ? Vert
                        : Rouge);

                Ligne(table, "Taux effectif de fiscalité",
                    Pourcentage(scenario.TauxEffectifFiscalite), index);
            });
        });
    }

    // ============================================================
    // SITUATION FISCALE OFFICIELLE
    // ============================================================

    private static void SectionSituationOfficielle(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        container.Column(column =>
        {
            column.Spacing(8);

            column.Item().Element(c =>
                TitreSection(c, "SITUATION DES DÉCLARATIONS FISCALES"));

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                });

                var index = 0;

                Ligne(table, "Mode de déduction officiel",
                    NomMode(rapport.ModeDeductionOfficiel), index++);

                Ligne(table, "Mode de déduction le plus avantageux",
                    NomMode(rapport.ModeDeductionLePlusAvantageux), index++);

                Ligne(table, "Écart entre les deux scénarios",
                    Argent(rapport.EcartImpotEntreScenarios), index++, true);

                Ligne(table, "Impôts exigibles",
                    Argent(rapport.TotalImpotsExigibles), index++);

                Ligne(table, "Impôts payés",
                    Argent(rapport.TotalImpotsPayes), index++);

                Ligne(
                    table,
                    "Solde restant dû",
                    Argent(rapport.TotalImpotsRestantDus),
                    index,
                    true,
                    rapport.TotalImpotsRestantDus > 0
                        ? Rouge
                        : Vert);
            });
        });
    }

    private static void BlocSoldeFiscal(
        IContainer container,
        RapportResultatFiscalDto rapport)
    {
        var soldePositif = rapport.TotalImpotsRestantDus > 0;

        container
            .Background(soldePositif ? RougeClair : VertClair)
            .Border(1)
            .BorderColor(soldePositif ? Rouge : Vert)
            .Padding(12)
            .Column(column =>
            {
                column.Spacing(5);

                column.Item()
                    .Text(soldePositif
                        ? "SITUATION : IMPÔTS À RÉGLER"
                        : "SITUATION : AUCUN SOLDE FISCAL RESTANT")
                    .FontSize(10)
                    .Bold()
                    .FontColor(soldePositif ? Rouge : Vert);

                column.Item()
                    .Text(Argent(rapport.TotalImpotsRestantDus))
                    .FontSize(17)
                    .Bold()
                    .FontColor(soldePositif ? Rouge : Vert);

                column.Item()
                    .Text(
                        $"Montant exigible : {Argent(rapport.TotalImpotsExigibles)} " +
                        $" | Montant payé : {Argent(rapport.TotalImpotsPayes)}")
                    .FontSize(8)
                    .FontColor(GrisFonce);
            });
    }

    // ============================================================
    // NOTE MÉTHODOLOGIQUE
    // ============================================================

    private static void SectionNote(IContainer container)
    {
        container
            .Background("#F1F5F9")
            .BorderLeft(3)
            .BorderColor(Bleu)
            .Padding(10)
            .Text(
                "NOTE MÉTHODOLOGIQUE : Les scénarios forfait de 30 % " +
                "et frais réels sont des simulations comparatives. " +
                "Ils ne modifient pas les déclarations fiscales officielles. " +
                "La situation des impôts exigibles et payés est établie " +
                "à partir des déclarations enregistrées et des règlements " +
                "fiscaux confirmés dans MarionGI.")
            .FontSize(8)
            .FontColor(Gris);
    }

    // ============================================================
    // TITRE DE SECTION
    // ============================================================

    private static void TitreSection(
        IContainer container,
        string titre)
    {
        container.Column(column =>
        {
            column.Item()
                .Text(titre)
                .FontSize(10)
                .Bold()
                .FontColor(Bleu);

            column.Item()
                .PaddingTop(3)
                .BorderBottom(1)
                .BorderColor(GrisClair);
        });
    }

    // ============================================================
    // LIGNES DES TABLEAUX
    // ============================================================

    private static void Ligne(
        TableDescriptor table,
        string libelle,
        string valeur,
        int index,
        bool gras = false,
        string? couleur = null)
    {
        var celluleLibelle = table.Cell()
            .Element(c => Cellule(c, index))
            .Text(libelle)
            .FontSize(7.5f)
            .FontColor(GrisFonce);

        if (gras)
            celluleLibelle.Bold();

        var celluleValeur = table.Cell()
            .Element(c => Cellule(c, index))
            .AlignRight()
            .Text(valeur)
            .FontSize(7.5f)
            .FontColor(couleur ?? GrisFonce);

        if (gras)
            celluleValeur.Bold();
    }

    private static void LigneComparaison(
        TableDescriptor table,
        string libelle,
        string forfait,
        string fraisReels,
        int index,
        bool gras = false)
    {
        var celluleLibelle = table.Cell()
            .Element(c => Cellule(c, index))
            .Text(libelle)
            .FontSize(7.5f)
            .FontColor(GrisFonce);

        if (gras)
            celluleLibelle.Bold();

        var celluleForfait = table.Cell()
            .Element(c => Cellule(c, index))
            .AlignRight()
            .Text(forfait)
            .FontSize(7.5f)
            .FontColor(GrisFonce);

        if (gras)
            celluleForfait.Bold();

        var celluleFraisReels = table.Cell()
            .Element(c => Cellule(c, index))
            .AlignRight()
            .Text(fraisReels)
            .FontSize(7.5f)
            .FontColor(GrisFonce);

        if (gras)
            celluleFraisReels.Bold();
    }

    private static void CelluleEntete(
        IContainer container,
        string texte)
    {
        container
            .Background(Bleu)
            .PaddingVertical(5)
            .PaddingHorizontal(5)
            .Text(texte)
            .FontSize(8)
            .Bold()
            .FontColor(Colors.White);
    }

    private static IContainer Cellule(
        IContainer container,
        int index)
    {
        return container
            .Background(index % 2 == 0 ? Fond : Colors.White)
            .BorderBottom(0.5f)
            .BorderColor(GrisClair)
            // Réduction de 5 à 2,5 points.
            .PaddingVertical(2.5f)
            .PaddingHorizontal(5);
    }

    // ============================================================
    // FORMATAGE
    // ============================================================

    private static string Argent(decimal montant)
    {
        return montant.ToString("N0", CultureFr) + " FCFA";
    }

    private static string Pourcentage(decimal valeur)
    {
        return valeur.ToString("N1", CultureFr) + " %";
    }

    private static string NomMode(ModeDeductionCharges? mode)
    {
        return mode switch
        {
            ModeDeductionCharges.Forfait30Pourcent =>
                "Forfait de 30 %",

            ModeDeductionCharges.FraisReels =>
                "Frais réels",

            _ => "Non défini"
        };
    }
}
