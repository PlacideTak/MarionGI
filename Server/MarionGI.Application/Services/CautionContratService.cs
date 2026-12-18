using MarionGI.Application.Dtos;
using MarionGI.Application.Interfaces;

namespace MarionGI.Application;

public class CautionContratService : ICautionContratService
{
    private readonly ICautionContratRepository _cautionRepository;
    private readonly IRetenueCautionRepository _retenueRepository;
    private readonly IRemboursementCautionRepository _remboursementRepository;

    public CautionContratService(
        ICautionContratRepository cautionRepository,
        IRetenueCautionRepository retenueRepository,
        IRemboursementCautionRepository remboursementRepository)
    {
        _cautionRepository = cautionRepository;
        _retenueRepository = retenueRepository;
        _remboursementRepository = remboursementRepository;
    }

    public async Task<CautionContratDto> ObtenirSituationCautionAsync(
        Guid contratId,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        var contrat = await _cautionRepository.GetContratAsync(
            contratId,
            societeId,
            cancellationToken);

        if (contrat == null)
            throw new InvalidOperationException(
                "Contrat introuvable ou inaccessible.");

        var cautionEncaissee =
            await _cautionRepository.GetCautionEncaisseeAsync(
                contratId,
                cancellationToken);

        var totalRetenu =
            await _retenueRepository.GetTotalRetenuAsync(
                contratId,
                cancellationToken);

        var totalRembourse =
            await _remboursementRepository.GetTotalRembourseAsync(
                contratId,
                cancellationToken);

        var soldeDisponible =
            cautionEncaissee - totalRetenu - totalRembourse;

        return new CautionContratDto
        {
            ContratId = contrat.Id,
            StatutContrat = contrat.Statut,
            MontantCautionPrevu = contrat.MontantCaution,
            MontantCautionEncaissee = cautionEncaissee,
            TotalRetenu = totalRetenu,
            TotalRembourse = totalRembourse,
            SoldeDisponible = soldeDisponible
        };
    }
}
