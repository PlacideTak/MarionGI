using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class ImpotFiscalDetailDto
{
    public int DeclarationFiscaleId { get; set; }

    public TypeImpotFiscal TypeImpot { get; set; }

    public string LibelleImpot { get; set; } = string.Empty;

    public decimal BaseImposable { get; set; }

    public decimal TauxApplicable { get; set; }

    public decimal MontantImpot { get; set; }

    public decimal MontantPaye { get; set; }

    public decimal SoldeRestant { get; set; }

    public DateTime? DateEcheance { get; set; }

    public bool EstPaye { get; set; }
}
