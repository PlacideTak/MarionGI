namespace MarionGI.Application.Dtos.Rapports;

public class EtatLocatifBienDto
{
    public Guid BienImmobilierId { get; set; }

    public string Reference { get; set; } = string.Empty;
    public string Nom { get; set; } = string.Empty;

    public string? Adresse { get; set; }
    public string? Ville { get; set; }
    public string? Quartier { get; set; }
    public string? TypeBien { get; set; }

    // Nombre d'unités
    public int NombreUnites { get; set; }
    public int NombreUnitesLouees { get; set; }
    public int NombreUnitesDisponibles { get; set; }
    public int NombreUnitesReservees { get; set; }
    public int NombreUnitesEnTravaux { get; set; }

    // Occupation et anomalies
    public decimal TauxOccupation { get; set; }
    public int NombreAnomalies { get; set; }

    // Revenus contractuels
    public decimal TotalLoyersMensuelsContractuels { get; set; }
    public decimal TotalChargesLocativesMensuellesContractuelles { get; set; }

    // Revenus potentiels
    public decimal TotalLoyersMensuelsPotentiels { get; set; }
    public decimal TotalChargesLocativesMensuellesPotentielles { get; set; }

    // Détail des unités
    public List<EtatLocatifUniteDto> Unites { get; set; } = new();
}
