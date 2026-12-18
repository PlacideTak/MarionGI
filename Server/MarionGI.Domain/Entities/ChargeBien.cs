using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class ChargeBien : BaseEntity
{
    public Guid BienImmobilierId { get; set; }
    public virtual BienImmobilier BienImmobilier { get; set; } = null!;

    public Guid? UniteLocativeId { get; set; }
    public virtual UniteLocative? UniteLocative { get; set; }

    public DateTime DateDepense { get; set; }
    public DateTime? DateFacture { get; set; }

    public TypeCharge TypeCharge { get; set; }
    public string Description { get; set; } = string.Empty;

    public string? NomFournisseur { get; set; }
    public string? NumeroContribuableFournisseur { get; set; }

    public decimal MontantTTC { get; set; }
    public decimal? MontantHT { get; set; }
    public decimal? MontantTVA { get; set; }

    public string? ReferenceFacture { get; set; }
    public string? CheminJustificatif { get; set; }

    public StatutDeductibilite StatutDeductibilite { get; set; }
        = StatutDeductibilite.AQualifier;

    public decimal? MontantDeductibleFiscalement { get; set; }
    public string? JustificationNonDeductibilite { get; set; }
    public DateTime? DateValidationFiscale { get; set; }

    public string? Observations { get; set; }

    public virtual ICollection<PaiementChargeBien> Paiements { get; set; }
        = new List<PaiementChargeBien>();
}