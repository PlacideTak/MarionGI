using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;
// ============================================================
// RÉPARTITION DES UNITÉS PAR STATUT
// ============================================================

public class RepartitionOccupationDto
{
    public StatutDisponibilite Statut { get; set; }

    public string Libelle { get; set; } = string.Empty;

    public int NombreUnites { get; set; }

    public decimal Pourcentage { get; set; }
}