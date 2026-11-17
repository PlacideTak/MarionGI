namespace MarionGI.Application.Dtos;
/// <summary>
/// DTO de consultation détaillée d'un dossier fiscal.
/// </summary>
public class DossierFiscalDetailDto : DossierFiscalDto
{
    public List<DeclarationFiscaleResumeDto> Declarations { get; set; } = [];
}