using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class ReglementFiscal : BaseEntity
{
    // Déclaration fiscale concernée.
    public Guid DeclarationFiscaleId { get; set; }

    public virtual DeclarationFiscale DeclarationFiscale { get; set; }
        = null!;

    // Nature du règlement.
    public TypeReglementFiscal TypeReglement { get; set; }

    // Montant effectivement versé.
    public decimal Montant { get; set; }

    // Date effective du paiement.
    public DateTime DatePaiement { get; set; }

    // Date de confirmation du règlement.
    public DateTime? DateConfirmation { get; set; }

    // Moyen de règlement.
    // Réutilisation de l'énumération existante.
    public ModePaiement ModePaiement { get; set; }

    // État du règlement.
    public StatutReglementFiscal Statut { get; set; }
        = StatutReglementFiscal.EnAttente;

    // Référence du paiement auprès de l'administration fiscale
    // ou de l'établissement financier.
    public string? ReferencePaiement { get; set; }

    // Référence de la quittance fiscale.
    public string? ReferenceQuittance { get; set; }

    // Justificatif du règlement.
    public string? CheminJustificatif { get; set; }

    // Informations complémentaires.
    public string? Observations { get; set; }

    // Utilisateur ayant enregistré le règlement.
    public Guid? EnregistreParUtilisateurId { get; set; }
}
