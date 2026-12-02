using System;
namespace MarionGI.Application.Dtos.Rapports;

public class EtatLocatifDto
{
    // Informations générales
    public DateTime DateRapport { get; set; }

    // Nombre de biens et d'unités
    public int NombreBiens { get; set; }
    public int NombreUnites { get; set; }

    // Répartition des unités
    public int NombreUnitesLouees { get; set; }
    public int NombreUnitesDisponibles { get; set; }
    public int NombreUnitesReservees { get; set; }
    public int NombreUnitesEnTravaux { get; set; }

    // Occupation
    public decimal TauxOccupation { get; set; }

    // Anomalies
    public int NombreAnomalies { get; set; }

    // Revenus mensuels contractuels
    public decimal TotalLoyersMensuelsContractuels { get; set; }
    public decimal TotalChargesLocativesMensuellesContractuelles { get; set; }

    // Revenus mensuels potentiels
    public decimal TotalLoyersMensuelsPotentiels { get; set; }
    public decimal TotalChargesLocativesMensuellesPotentielles { get; set; }

    // Détail des immeubles
    public List<EtatLocatifBienDto> Biens { get; set; } = new();
}
