namespace MarionGI.Application.Dtos.Rapports;

public class UniteEtatLocatifDto
{
    public Guid UniteLocativeId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string TypeUnite { get; set; } = string.Empty;

    public decimal Superficie { get; set; }

    public int? NombrePieces { get; set; }

    public int? Etage { get; set; }

    // Situation locative à la date du rapport
    public string Statut { get; set; } = string.Empty;

    public bool EstLouee { get; set; }

    public bool EstEnAnomalie { get; set; }

    public string? DescriptionAnomalie { get; set; }

    // Potentiel locatif de l'unité
    public decimal LoyerMensuelPotentiel { get; set; }

    public decimal ChargesLocativesMensuellesPotentielles { get; set; }

    // Informations du contrat couvrant la date du rapport
    public Guid? ContratId { get; set; }

    public string? ReferenceContrat { get; set; }

    public Guid? LocataireId { get; set; }

    public string? NomLocataire { get; set; }

    public DateTime? DateDebutContrat { get; set; }

    public DateTime? DateFinContrat { get; set; }

    public DateTime? DateResiliation { get; set; }

    // Conditions financières contractuelles
    public decimal? LoyerMensuelContractuel { get; set; }

    public decimal? ChargesLocativesMensuellesContractuelles { get; set; }
}