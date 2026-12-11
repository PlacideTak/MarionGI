namespace MarionGI.Application.Dtos.Rapports;

public class UnitePatrimoineDto
{
    public Guid UniteId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string TypeUnite { get; set; } = string.Empty;

    public decimal Superficie { get; set; }

    public int Statut { get; set; }

    public string LibelleStatut { get; set; } = string.Empty;

    public bool EstLouee { get; set; }

    public bool AUnContratEnAttente { get; set; }

    public decimal LoyerPotentiel { get; set; }

    public decimal ChargesPotentielles { get; set; }

    public int? NombreJoursVacance { get; set; }

    public ContratPatrimoineDto? ContratActif { get; set; }

    public ContratPatrimoineDto? DernierContratInactif { get; set; }
}


