namespace MarionGI.Application.Dtos.Rapports;

public class EtatLocatifUniteDto
{
    public Guid UniteLocativeId { get; set; }

    public string Reference { get; set; } = string.Empty;
    public string? TypeUnite { get; set; }

    public decimal? Superficie { get; set; }
    public int? NombrePieces { get; set; }
    public int? Etage { get; set; }

    public string Statut { get; set; } = string.Empty;

    // État locatif
    public bool EstLouee { get; set; }

    // Anomalies
    public bool EstEnAnomalie { get; set; }
    public string? DescriptionAnomalie { get; set; }

    // Loyers potentiels
    public decimal LoyerMensuelPotentiel { get; set; }
    public decimal ChargesLocativesMensuellesPotentielles { get; set; }

    // Contrat
    public Guid? ContratId { get; set; }
    public string? ReferenceContrat { get; set; }

    // Locataire
    public Guid? LocataireId { get; set; }
    public string? NomLocataire { get; set; }

    // Dates contractuelles
    public DateTime? DateDebutContrat { get; set; }
    public DateTime? DateFinContrat { get; set; }
    public DateTime? DateResiliation { get; set; }

    // Montants contractuels
    public decimal LoyerMensuelContractuel { get; set; }
    public decimal ChargesLocativesMensuellesContractuelles { get; set; }
}
