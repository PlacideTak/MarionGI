using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class DetailImpotFiscalDto
{
    public Guid? DeclarationFiscaleId { get; set; }

    public Guid? BienImmobilierId { get; set; }

    public string? NomBien { get; set; }

    public TypeImpotFiscal TypeImpot { get; set; }

    public decimal BaseImposable { get; set; }

    public decimal MontantImpotPrincipal { get; set; }

    public decimal MontantCac { get; set; }

    public decimal MontantImpotTotal { get; set; }

    public decimal MontantPaye { get; set; }

    public decimal SoldeRestantDu { get; set; }

    public DateTime? DateEcheance { get; set; }

    public StatutDeclarationFiscale? StatutDeclaration { get; set; }

    public List<ReglementFiscalDto> Reglements { get; set; } = new();
}

