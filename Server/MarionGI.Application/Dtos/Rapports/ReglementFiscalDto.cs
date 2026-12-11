using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class ReglementFiscalDto
{
    public Guid Id { get; set; }

    public TypeReglementFiscal TypeReglement { get; set; }

    public decimal Montant { get; set; }

    public DateTime DatePaiement { get; set; }

    public DateTime? DateConfirmation { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public StatutReglementFiscal Statut { get; set; }

    public string? ReferencePaiement { get; set; }

    public string? ReferenceQuittance { get; set; }
}

