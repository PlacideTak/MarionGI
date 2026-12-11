using MarionGI.Domain.Entities;

namespace MarionGI.Application.Interfaces;

public interface IRapportResultatFiscalRepository
{
    Task<List<ChargeBien>> ObtenirChargesReellesPayeesAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<decimal> ObtenirTotalLoyersEncaissesAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<List<DeclarationChargeBien>> ObtenirChargesAdmissiblesAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<List<DeclarationFiscale>> ObtenirDeclarationsFiscalesAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<List<ReglementFiscal>> ObtenirReglementsFiscalAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<List<ValeurFiscaleBien>> ObtenirValeursFiscalesBiensAsync(
        Guid societeId,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<List<ParametreFiscal>> ObtenirParametresFiscauxAsync(
        string codeRegime,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken cancellationToken);

    Task<string> ObtenirNomSocieteAsync(
    Guid societeId,
    CancellationToken cancellationToken);
}
