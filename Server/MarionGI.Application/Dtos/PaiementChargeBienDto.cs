using MarionGI.Domain.Enums;


namespace MarionGI.Application.Dtos;
public class PaiementChargeBienDto
{
    public Guid Id { get; set; }

    public decimal MontantPaye { get; set; }

    public DateTime DatePaiement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}
