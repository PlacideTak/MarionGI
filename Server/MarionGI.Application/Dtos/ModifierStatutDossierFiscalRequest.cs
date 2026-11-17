using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;
/// <summary>
/// Requête de modification du statut d'un dossier fiscal.
/// </summary>
public class ModifierStatutDossierFiscalRequest
{
    public StatutDossierFiscal Statut { get; set; }
}
