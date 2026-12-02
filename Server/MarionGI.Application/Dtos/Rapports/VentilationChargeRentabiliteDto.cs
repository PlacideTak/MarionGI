using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class VentilationChargeRentabiliteDto
{
    public TypeCharge TypeCharge { get; set; }

    public decimal MontantEngage { get; set; }

    public decimal MontantPaye { get; set; }

    public int NombreDepenses { get; set; }
}
