using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class NotificationEmail : BaseEntity
{
    // Paiement auquel se rapporte le courriel.
    public Guid PaiementId { get; set; }

    public Paiement Paiement { get; set; } = null!;

    // Coordonnées conservées au moment de la confirmation.
    // Elles restent stables même si le profil du locataire change.
    public string EmailDestinataire { get; set; } = string.Empty;

    public string NomDestinataire { get; set; } = string.Empty;

    public string Sujet { get; set; } = string.Empty;

    // État du traitement par le service en arrière-plan.
    public StatutNotificationEmail Statut { get; set; }
        = StatutNotificationEmail.EnAttente;

    public int NombreTentatives { get; set; }

    public DateTime DateProchaineTentative { get; set; }
        = DateTime.UtcNow;

    public DateTime? DateDerniereTentative { get; set; }

    public DateTime? DatePriseEnCharge { get; set; }

    public DateTime? DateEnvoi { get; set; }

    public string? DerniereErreur { get; set; }
}
