using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class HistoriqueStatutUniteLocative : BaseEntity
{
    // Unité locative concernée.
    public Guid UniteLocativeId { get; set; }

    public UniteLocative UniteLocative { get; set; } = null!;

    // Ancien statut.
    // Nullable pour permettre l'enregistrement initial.
    public StatutDisponibilite? AncienStatut { get; set; }

    // Nouveau statut.
    public StatutDisponibilite NouveauStatut { get; set; }

    // Date effective du changement.
    public DateTime DateChangement { get; set; }

    // Indique s'il s'agit de l'état initial enregistré.
    public bool EstEtatInitial { get; set; }

    // Informations complémentaires.
    public string? Observations { get; set; }
}