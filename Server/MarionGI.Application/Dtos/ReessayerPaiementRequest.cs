using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos;
public class ReessayerPaiementRequest
{
    public Guid PaiementId { get; set; }

    public ModePaiement ModePaiement { get; set; }

    public string Telephone { get; set; } = string.Empty;
}