namespace MarionGI.Application.Dtos.Rapports;

public class AnalyseImputabiliteDto
{
    public int NombreImputablesSociete { get; set; }

    public int NombreImputablesLocataire { get; set; }

    public int NombreIndetermines { get; set; }

    public decimal PourcentageSociete { get; set; }

    public decimal PourcentageLocataire { get; set; }

    public decimal PourcentageIndetermine { get; set; }
}
