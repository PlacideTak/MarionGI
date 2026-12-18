namespace MarionGI.Domain.Entities;

public class RetenueCaution : BaseEntity
{
    public Guid ContratId { get; set; }

    public virtual Contrat Contrat { get; set; } = null!;

    public decimal MontantRetenu { get; set; }

    public DateTime DateRetenue { get; set; }

    public string Motif { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}