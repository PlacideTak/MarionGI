using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;
// ============================================================
// DÉTAIL DES UNITÉS VACANTES
// ============================================================

public class UniteVacanteDto
{
    public Guid UniteLocativeId { get; set; }

    public Guid BienImmobilierId { get; set; }

    public string NomBien { get; set; } = string.Empty;

    public string ReferenceBien { get; set; } = string.Empty;

    public string ReferenceUnite { get; set; } = string.Empty;

    public TypeUniteLocative TypeUnite { get; set; }

    public StatutDisponibilite Statut { get; set; }

    public DateTime? DateDebutVacance { get; set; }

    public int? NombreJoursVacance { get; set; }

    public DateTime? DateFinDernierContrat { get; set; }

    public decimal LoyerMensuelPotentiel { get; set; }
}