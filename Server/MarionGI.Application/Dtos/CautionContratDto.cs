using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;

public class CautionContratDto
{
    public Guid ContratId { get; set; }

    public StatutContrat StatutContrat { get; set; }

    // Montant prévu dans le contrat.
    public decimal MontantCautionPrevu { get; set; }

    // Montant réellement encaissé et confirmé.
    public decimal MontantCautionEncaissee { get; set; }

    // Total des retenues déjà enregistrées.
    public decimal TotalRetenu { get; set; }

    // Total des remboursements déjà enregistrés.
    public decimal TotalRembourse { get; set; }

    // Solde encore disponible pour une retenue ou un remboursement.
    public decimal SoldeDisponible { get; set; }
}
