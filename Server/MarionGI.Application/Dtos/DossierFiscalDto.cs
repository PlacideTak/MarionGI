using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;
/// <summary>
/// DTO de consultation d'un dossier fiscal.
/// </summary>
public class DossierFiscalDto
{
    public Guid Id { get; set; }

    public Guid SocieteId { get; set; }

    public string SocieteNom { get; set; } = string.Empty;

    public int AnneeFiscale { get; set; }

    public DateTime DateOuverture { get; set; }

    public DateTime? DateCloture { get; set; }

    public StatutDossierFiscal Statut { get; set; }

    public int NombreDeclarations { get; set; }

    public DateTime DateCreation { get; set; }
}