using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportEncaissementRecouvrementRepository
{
    Task<List<Contrat>> ObtenirContratsAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);

    Task<List<Paiement>> ObtenirPaiementsConfirmesAsync(
        List<Guid> contratIds,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken = default);
}
