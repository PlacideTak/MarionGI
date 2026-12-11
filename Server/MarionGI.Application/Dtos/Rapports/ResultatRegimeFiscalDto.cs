using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class ResultatRegimeFiscalDto
{
    public ModeDeductionCharges ModeDeduction { get; set; }

    public decimal RevenusBruts { get; set; }

    public decimal ChargesForfaitaires { get; set; }

    public decimal ChargesReellesDeclarees { get; set; }

    public decimal ChargesReellesAdmissibles { get; set; }

    public decimal RevenuNetFoncier { get; set; }

    public decimal BaseImposable { get; set; }

    public decimal ImpotPrincipal { get; set; }

    public decimal CentimesAdditionnelsCommunaux { get; set; }

    public decimal ImpotTotal { get; set; }

    public decimal PrecomptesImputables { get; set; }

    public decimal AcomptesVerses { get; set; }

    public decimal SoldeImpot { get; set; }

    public decimal ResultatNetApresImpot { get; set; }

    public bool CalculValide { get; set; }

    public List<string> Anomalies { get; set; } = [];
}
