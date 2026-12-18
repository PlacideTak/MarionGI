using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class PaiementChargeBien : BaseEntity
{
    public Guid ChargeBienId { get; set; }
    public virtual ChargeBien ChargeBien { get; set; } = null!;

    public decimal MontantPaye { get; set; }
    public DateTime DatePaiement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }
    public string? CheminJustificatif { get; set; }
    public string? Observations { get; set; }
}

