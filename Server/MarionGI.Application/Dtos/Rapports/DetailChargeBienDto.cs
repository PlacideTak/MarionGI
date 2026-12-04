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

    public DateTime? DatePaiement { get; set; }

    public bool EstPayee { get; set; }
}