using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class DetailChargeBienDto
{
    public Guid Id { get; set; }

    public Guid BienImmobilierId { get; set; }

    public string ReferenceBien { get; set; } = string.Empty;

    public string NomBien { get; set; } = string.Empty;

    public Guid? UniteLocativeId { get; set; }

    public string? ReferenceUnite { get; set; }

    public DateTime DateDepense { get; set; }

    public TypeCharge TypeCharge { get; set; }

    public string Categorie { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? NomFournisseur { get; set; }

    public decimal MontantTTC { get; set; }

    // Somme des paiements réellement effectués.
    public decimal MontantPaye { get; set; }

    // Solde restant à payer.
    public decimal MontantImpaye { get; set; }

    // Date du dernier paiement effectué.
    public DateTime? DatePaiement { get; set; }

    // Vrai uniquement si la dépense est intégralement payée.
    public bool EstPayee { get; set; }
}