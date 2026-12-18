using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;

public class RemboursementCautionDto
{
    public Guid Id { get; set; }

    public Guid ContratId { get; set; }

    public decimal MontantRembourse { get; set; }

    public DateTime DateRemboursement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}
