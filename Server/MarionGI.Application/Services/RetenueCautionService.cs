using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class RetenueCautionService : IRetenueCautionService
{
    private readonly ICautionContratRepository _cautionRepository;
    private readonly IRetenueCautionRepository _retenueRepository;
    private readonly IRemboursementCautionRepository _remboursementRepository;

    public RetenueCautionService(
        ICautionContratRepository cautionRepository,
        IRetenueCautionRepository retenueRepository,
        IRemboursementCautionRepository remboursementRepository)
    {
        _cautionRepository = cautionRepository;
        _retenueRepository = retenueRepository;
        _remboursementRepository = remboursementRepository;
    }

    public async Task<List<RetenueCautionDto>> ObtenirRetenuesAsync(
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

        var retenues = await _retenueRepository.GetByContratAsync(
            contratId,
            cancellationToken);

        return retenues.Select(r => new RetenueCautionDto
        {
            Id = r.Id,
            ContratId = r.ContratId,
            MontantRetenu = r.MontantRetenu,
            DateRetenue = r.DateRetenue,
            Motif = r.Motif,
            Description = r.Description,
            CheminJustificatif = r.CheminJustificatif,
            Observations = r.Observations
        }).ToList();
    }


    public async Task<RetenueCaution> EnregistrerRetenueAsync(
        RetenueCautionRequest request,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await _retenueRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                if (request.ContratId == Guid.Empty)
                    throw new InvalidOperationException(
                        "Le contrat est obligatoire.");

                if (request.MontantRetenu <= 0)
                    throw new InvalidOperationException(
                        "Le montant de la retenue doit être supérieur à zéro.");

                if (string.IsNullOrWhiteSpace(request.Motif))
                    throw new InvalidOperationException(
                        "Le motif de la retenue est obligatoire.");

                // Verrou commun pour synchroniser les retenues
                // et les remboursements sur le même contrat.
                await _cautionRepository.VerrouillerContratAsync(
                    request.ContratId,
                    ct);

                var contrat = await _cautionRepository.GetContratAsync(
                    request.ContratId,
                    societeId,
                    ct);

                if (contrat == null)
                    throw new InvalidOperationException(
                        "Contrat introuvable ou inaccessible.");

                if (contrat.Statut != StatutContrat.Expire &&
                    contrat.Statut != StatutContrat.Resilie)
                {
                    throw new InvalidOperationException(
                        "Une retenue de caution est autorisée uniquement pour un contrat expiré ou résilié.");
                }

                var cautionEncaissee =
                    await _cautionRepository.GetCautionEncaisseeAsync(
                        request.ContratId,
                        ct);

                var totalRetenu =
                    await _retenueRepository.GetTotalRetenuAsync(
                        request.ContratId,
                        ct);

                var totalRembourse =
                    await _remboursementRepository.GetTotalRembourseAsync(
                        request.ContratId,
                        ct);

                var soldeDisponible =
                    cautionEncaissee - totalRetenu - totalRembourse;

                if (request.MontantRetenu > soldeDisponible)
                {
                    throw new InvalidOperationException(
                        $"Le montant demandé dépasse le solde disponible de {soldeDisponible:N0} FCFA.");
                }

                var retenue = new RetenueCaution
                {
                    ContratId = request.ContratId,
                    MontantRetenu = request.MontantRetenu,
                    DateRetenue = request.DateRetenue,
                    Motif = request.Motif.Trim(),
                    Description = request.Description?.Trim(),
                    CheminJustificatif = request.CheminJustificatif,
                    Observations = request.Observations?.Trim()
                };

                await _retenueRepository.AddAsync(retenue, ct);

                await _retenueRepository.SaveChangesAsync(ct);

                return retenue;
            },
            cancellationToken);
    }


}
