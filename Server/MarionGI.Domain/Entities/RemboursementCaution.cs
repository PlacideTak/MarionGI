using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class RemboursementCaution : BaseEntity
{
    public Guid ContratId { get; set; }

    public virtual Contrat Contrat { get; set; } = null!;

    public decimal MontantRembourse { get; set; }

    public DateTime DateRemboursement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}
