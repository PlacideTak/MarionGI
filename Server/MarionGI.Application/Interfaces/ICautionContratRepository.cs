using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface ICautionContratRepository
{
    Task<Contrat?> GetContratAsync(
        Guid contratId,
        Guid societeId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetCautionEncaisseeAsync(
        Guid contratId,
        CancellationToken cancellationToken = default);

    Task VerrouillerContratAsync(
        Guid contratId,
        CancellationToken cancellationToken = default);
}

