using MarionGI.Domain.Enums;

namespace MarionGI.Domain.Entities;

public class DeclarationBienFiscal : BaseEntity
{
    // Déclaration fiscale globale concernée.
    public Guid DeclarationFiscaleId { get; set; }

    public virtual DeclarationFiscale DeclarationFiscale { get; set; } = null!;

    // Bien immobilier pris en compte dans la déclaration.
    public Guid BienImmobilierId { get; set; }

    public virtual BienImmobilier BienImmobilier { get; set; } = null!;

    // Valeur fiscale source utilisée pour le calcul.
    public Guid ValeurFiscaleBienId { get; set; }

    public virtual ValeurFiscaleBien ValeurFiscaleBien { get; set; } = null!;

    // Copie du montant de la valeur fiscale au moment du calcul.
    public decimal MontantValeurRetenue { get; set; }

    // Type de valeur utilisé : estimée, déclarée,
    // officielle ou issue d'une expertise.
    public TypeValeurFiscale TypeValeurRetenue { get; set; }
}