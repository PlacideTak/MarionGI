using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Requests;

public class CreerReglementFiscalRequest
{
    public Guid DeclarationFiscaleId { get; set; }

    public TypeReglementFiscal TypeReglement { get; set; }

    public decimal Montant { get; set; }

    public DateTime DatePaiement { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? ReferenceQuittance { get; set; }

    public string? CheminJustificatif { get; set; }

    public string? Observations { get; set; }

    public Guid? EnregistreParUtilisateurId { get; set; }
}