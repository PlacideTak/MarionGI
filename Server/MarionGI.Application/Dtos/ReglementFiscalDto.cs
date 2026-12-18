using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;

public class ReglementFiscalDto
{
    public Guid Id { get; set; }

    public Guid DeclarationFiscaleId { get; set; }

    public int AnneeFiscale { get; set; }

    public TypeImpotFiscal TypeImpot { get; set; }

    public TypeReglementFiscal TypeReglement { get; set; }

    public decimal Montant { get; set; }

    public DateTime DatePaiement { get; set; }

    public DateTime? DateConfirmation { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public StatutReglementFiscal Statut { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? ReferenceQuittance { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }

    public Guid? EnregistreParUtilisateurId { get; set; }

    public DateTime DateCreation { get; set; }
}