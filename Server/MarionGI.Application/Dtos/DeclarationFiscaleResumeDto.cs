using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;
/// <summary>
/// Résumé d'une déclaration fiscale rattachée à un dossier.
/// </summary>
public class DeclarationFiscaleResumeDto
{
    public Guid Id { get; set; }

    public TypeImpotFiscal TypeImpot { get; set; }

    public Guid? BienImmobilierId { get; set; }

    public string? BienImmobilierNom { get; set; }

    public decimal? BaseImposable { get; set; }

    public decimal MontantImpot { get; set; }

    public decimal? MontantImpotPrincipal { get; set; }

    public decimal? MontantCac { get; set; }

    public decimal? SoldeImpot { get; set; }

    public DateTime? DateDeclaration { get; set; }

    public DateTime? DateEcheance { get; set; }

    public StatutDeclarationFiscale Statut { get; set; }
}

