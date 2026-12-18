using MarionGI.Application.Dtos;
using MarionGI.Application.Dtos.Requests;
using MarionGI.Application.Interfaces;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Application;

public class RemboursementCautionService : IRemboursementCautionService
{
    private readonly ICautionContratRepository _cautionRepository;
    private readonly IRetenueCautionRepository _retenueRepository;
    private readonly IRemboursementCautionRepository _remboursementRepository;

    public RemboursementCautionService(
        ICautionContratRepository cautionRepository,
        IRetenueCautionRepository retenueRepository,
        IRemboursementCautionRepository remboursementRepository)
    {
        _cautionRepository = cautionRepository;
        _retenueRepository = retenueRepository;
        _remboursementRepository = remboursementRepository;
    }

    public async Task<List<RemboursementCautionDto>> ObtenirRemboursementsAsync(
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

        var remboursements =
            await _remboursementRepository.GetByContratAsync(
                contratId,
                cancellationToken);

        return remboursements.Select(r => new RemboursementCautionDto
        {
            Id = r.Id,
            ContratId = r.ContratId,
            MontantRembourse = r.MontantRembourse,
            DateRemboursement = r.DateRemboursement,
            ModePaiement = r.ModePaiement,
            ReferencePaiement = r.ReferencePaiement,
            CheminJustificatif = r.CheminJustificatif,
            Observations = r.Observations
        }).ToList();
    }


    public async Task<RemboursementCaution> EnregistrerRemboursementAsync(
        RemboursementCautionRequest request,
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await _remboursementRepository.ExecuteInTransactionAsync(
            async ct =>
            {
                if (request.ContratId == Guid.Empty)
                    throw new InvalidOperationException(
                        "Le contrat est obligatoire.");

                if (request.MontantRembourse <= 0)
                    throw new InvalidOperationException(
                        "Le montant du remboursement doit être supérieur à zéro.");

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
                        "Un remboursement de caution est autorisé uniquement pour un contrat expiré ou résilié.");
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

                if (request.MontantRembourse > soldeDisponible)
                {
                    throw new InvalidOperationException(
                        $"Le montant demandé dépasse le solde disponible de {soldeDisponible:N0} FCFA.");
                }

                var remboursement = new RemboursementCaution
                {
                    ContratId = request.ContratId,
                    MontantRembourse = request.MontantRembourse,
                    DateRemboursement = request.DateRemboursement,
                    ModePaiement = request.ModePaiement,
                    ReferencePaiement = request.ReferencePaiement?.Trim(),
                    CheminJustificatif = request.CheminJustificatif,
                    Observations = request.Observations?.Trim()
                };

                await _remboursementRepository.AddAsync(
                    remboursement,
                    ct);

                await _remboursementRepository.SaveChangesAsync(ct);

                return remboursement;
            },
            cancellationToken);
    }

}
