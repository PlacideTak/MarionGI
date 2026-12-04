namespace MarionGI.Application.Dtos.Rapports;
// ============================================================
// ÉVOLUTION MENSUELLE
// ============================================================

public class EvolutionOccupationMensuelleDto
{
    public int Annee { get; set; }

    public int Mois { get; set; }

    public string LibelleMois { get; set; } = string.Empty;

    public decimal NombreUnitesExploitablesMoyen { get; set; }

    public decimal NombreUnitesOccupeesMoyen { get; set; }

    public decimal TauxOccupation { get; set; }

    public decimal TauxVacance { get; set; }
}

