namespace MarionGI.Application.Dtos.Rapports;

public class ContratPatrimoineDto
{
    public Guid ContratId { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string LocataireNom { get; set; } = string.Empty;

    public string LocatairePrenom { get; set; } = string.Empty;

    public string LocataireTelephone { get; set; } = string.Empty;

    public string LocataireNomComplet =>
        $"{LocatairePrenom} {LocataireNom}".Trim();

    public DateTime DateDebut { get; set; }

    public DateTime? DateFin { get; set; }

    public DateTime? DateResiliation { get; set; }

    public decimal MontantLoyer { get; set; }

    public decimal MontantChargesLocatives { get; set; }

    public decimal MontantCaution { get; set; }

    public int Statut { get; set; }

    public string LibelleStatut { get; set; } = string.Empty;

    public int? NombreJoursAvantExpiration { get; set; }
}
