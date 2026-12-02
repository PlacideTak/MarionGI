namespace MarionGI.Application.Dtos.Rapports;

public class BienEtatLocatifDto
{
    public Guid BienImmobilierId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string Nom { get; set; } = string.Empty;

    public string Adresse { get; set; } = string.Empty;

    public string Ville { get; set; } = string.Empty;

    public string Quartier { get; set; } = string.Empty;

    public string TypeBien { get; set; } = string.Empty;

    // Synthèse des unités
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

    public List<UniteEtatLocatifDto> Unites { get; set; } = [];
}