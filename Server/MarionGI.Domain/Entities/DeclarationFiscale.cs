using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class DeclarationFiscale : BaseEntity
{
    // Propriétaire concerné : particulier ou société.
    public Guid SocieteId { get; set; }

    public virtual Societe Societe { get; set; } = null!;

    // Bien concerné, si la déclaration porte sur un bien précis.
    // Null pour une déclaration globale.
    public Guid? BienImmobilierId { get; set; }

    public virtual BienImmobilier? BienImmobilier { get; set; }

    // Année fiscale concernée.
    public int AnneeFiscale { get; set; }

    // Nature de l'impôt concerné.
    public TypeImpotFiscal TypeImpot { get; set; }

    // Base imposable, si elle est connue.
    public decimal? BaseImposable { get; set; }

    // Montant déclaré ou calculé.
    public decimal MontantImpot { get; set; }

    // Date limite de déclaration ou de paiement.
    public DateTime? DateEcheance { get; set; }

    // Date effective de déclaration.
    public DateTime? DateDeclaration { get; set; }

    // Référence de la déclaration ou de l'avis fiscal.
    public string? ReferenceDeclaration { get; set; }

    // Observations et informations complémentaires.
    public string? Observations { get; set; }

    // Statut de suivi dans MarionGI.
    public StatutDeclarationFiscale Statut { get; set; }

    // Option annuelle de déduction retenue.
    public Guid? OptionDeductionFiscaleId { get; set; }

    public virtual OptionDeductionFiscale? OptionDeductionFiscale { get; set; }

    public virtual ICollection<ReglementFiscal> Reglements { get; set; }
        = new List<ReglementFiscal>();

    // Copie du mode retenu au moment du calcul.
    public ModeDeductionCharges? ModeDeduction { get; set; }

    // Données du calcul des revenus fonciers.
    public decimal? TotalLoyersBruts { get; set; }

    public decimal? ChargesForfaitaires { get; set; }

    public decimal? ChargesReellesDeclarees { get; set; }

    public decimal? ChargesReellesAdmissibles { get; set; }

    public decimal? RevenuNetFoncier { get; set; }

    // Acomptes déjà versés.
    public decimal? AcomptesVerses { get; set; }

    // Solde après imputation des acomptes.
    public decimal? SoldeImpot { get; set; }

    public DateTime? DateCalcul { get; set; }

    // Charges retenues pour le calcul des revenus fonciers.
    public virtual ICollection<DeclarationChargeBien> ChargesRetenues { get; set; }
        = new List<DeclarationChargeBien>();

    // Détail de l'impôt principal et des centimes additionnels communaux.
    public decimal? MontantImpotPrincipal { get; set; }

    public decimal? TauxCac { get; set; }

    public decimal? MontantCac { get; set; }

    // Dossier fiscal associé.
    public Guid DossierFiscalId { get; set; }

    public virtual DossierFiscal DossierFiscal { get; set; } = null!;

    // Suivi indépendant de la vérification fiscale.
    public StatutVerificationDeclarationFiscale StatutVerification { get; set; }
        = StatutVerificationDeclarationFiscale.NonSoumise;

    public DateTime? DateSoumissionVerification { get; set; }

    public DateTime? DateValidation { get; set; }

    public string? MotifRejet { get; set; }

    // Copie des taux appliqués au moment du calcul.
    public decimal? TauxImpotApplique { get; set; }

    public string? CodeRegleTauxImpot { get; set; }

    public string? ReferenceLegaleTauxImpot { get; set; }

    public string? CodeRegleTauxCac { get; set; }

    public string? ReferenceLegaleTauxCac { get; set; }

    // Biens immobiliers retenus dans le calcul global
    // de la taxe foncière.
    public virtual ICollection<DeclarationBienFiscal> BiensRetenus { get; set; }
        = new List<DeclarationBienFiscal>();
}