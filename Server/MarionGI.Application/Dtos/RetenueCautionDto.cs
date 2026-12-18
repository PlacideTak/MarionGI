namespace MarionGI.Application.Dtos;

public class RetenueCautionDto
{
    public Guid Id { get; set; }

    public Guid ContratId { get; set; }

    public decimal MontantRetenu { get; set; }

    public DateTime DateRetenue { get; set; }

    public string Motif { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }
}
