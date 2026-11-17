using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class DossierFiscal : BaseEntity
{
    public Guid SocieteId { get; set; }
    public virtual Societe Societe { get; set; } = null!;

    public int AnneeFiscale { get; set; }

    public DateTime DateOuverture { get; set; } = DateTime.UtcNow;

    public DateTime? DateCloture { get; set; }

    public StatutDossierFiscal Statut { get; set; }
        = StatutDossierFiscal.Ouvert;

    public virtual ICollection<DeclarationFiscale> DeclarationsFiscales
    { get; set; } = new List<DeclarationFiscale>();
}
