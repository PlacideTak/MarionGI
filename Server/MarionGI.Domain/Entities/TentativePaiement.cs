using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class TentativePaiement : BaseEntity
{
    public Guid PaiementId { get; set; }

    public Paiement Paiement { get; set; } = null!;

    public string ReferenceExterne { get; set; } = string.Empty;

    public string? TransIdFapshi { get; set; }

    public StatutTransaction Statut { get; set; }
        = StatutTransaction.EnAttente;

    public ModePaiement ModePaiement { get; set; }

    public string Telephone { get; set; } = string.Empty;

    public DateTime DateInitiation { get; set; }

    public DateTime? DateConfirmation { get; set; }

    public string? MotifEchec { get; set; }
}