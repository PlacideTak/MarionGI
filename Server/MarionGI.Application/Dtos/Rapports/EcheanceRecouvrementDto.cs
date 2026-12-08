using MarionGI.Domain.Enums;
using System;
namespace MarionGI.Application.Dtos.Rapports;

public class EcheanceRecouvrementDto
{
    public Guid ContratId { get; set; }
    public string ReferenceContrat { get; set; } = string.Empty;

    public Guid LocataireId { get; set; }
    public string NomLocataire { get; set; } = string.Empty;

    public Guid BienImmobilierId { get; set; }
    public string NomBien { get; set; } = string.Empty;

    public Guid UniteLocativeId { get; set; }
    public string ReferenceUnite { get; set; } = string.Empty;

    public DateTime DateDebutPeriode { get; set; }
    public DateTime DateFinPeriode { get; set; }
    public DateTime DateExigibilite { get; set; }

    public decimal LoyerExigible { get; set; }
    public decimal ChargesExigibles { get; set; }
    public decimal TotalExigible { get; set; }

    public decimal LoyerEncaisse { get; set; }
    public decimal ChargesEncaissees { get; set; }
    public decimal TotalEncaisse { get; set; }

    public decimal ResteARecouvrer { get; set; }

    public int JoursRetard { get; set; }

    public bool EstEnRetard { get; set; }
    public StatutEcheanceRecouvrement Statut { get; set; }
}
