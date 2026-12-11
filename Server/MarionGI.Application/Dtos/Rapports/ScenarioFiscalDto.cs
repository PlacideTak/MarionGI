using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class ScenarioFiscalDto
{
    public ModeDeductionCharges ModeDeduction { get; set; }

    public decimal TotalLoyersBruts { get; set; }

    public decimal ChargesReellesDeclarees { get; set; }

    public decimal ChargesReellesAdmissibles { get; set; }

    public decimal ChargesForfaitaires { get; set; }

    public decimal ChargesDeductibles { get; set; }

    public decimal RevenuNetFoncier { get; set; }

    public decimal BaseImposable { get; set; }

    public decimal MontantImpotPrincipal { get; set; }

    public decimal TauxCac { get; set; }

    public decimal MontantCac { get; set; }

    public decimal MontantImpotRevenusFonciers { get; set; }

    // Impôts communs, repris pour faciliter
    // l'affichage individuel du scénario.
    public decimal MontantImpotProprieteFonciere { get; set; }

    public decimal MontantAutresImpots { get; set; }

    public decimal TotalFiscalite { get; set; }

    // Résultat après déduction de la fiscalité calculée.
    public decimal ResultatApresFiscalite { get; set; }

    // Taux effectif de fiscalité par rapport aux loyers.
    public decimal TauxEffectifFiscalite { get; set; }
}

