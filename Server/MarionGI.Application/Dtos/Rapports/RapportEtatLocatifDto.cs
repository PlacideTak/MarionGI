namespace MarionGI.Application.Dtos.Rapports;

public class RapportEtatLocatifDto
{
    public DateTime DateRapport { get; set; }

    // Synthèse globale
    public int NombreBiens { get; set; }

    public int NombreUnites { get; set; }

    public int NombreUnitesLouees { get; set; }

    public int NombreUnitesDisponibles { get; set; }

    public int NombreUnitesReservees { get; set; }

    public int NombreUnitesEnTravaux { get; set; }

    public int NombreAnomalies { get; set; }

    public decimal TauxOccupation { get; set; }

    // Loyers et charges contractuels
    public decimal TotalLoyersMensuelsContractuels { get; set; }

    public decimal TotalChargesLocativesMensuellesContractuelles { get; set; }

    // Potentiel locatif des unités non louées
    public decimal TotalLoyersMensuelsPotentiels { get; set; }

    public decimal TotalChargesLocativesMensuellesPotentielles { get; set; }

    public List<BienEtatLocatifDto> Biens { get; set; } = [];
}