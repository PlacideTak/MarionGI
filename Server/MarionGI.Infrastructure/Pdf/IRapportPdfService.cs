using MarionGI.Application.Dtos.Rapports;
using System.Text.Json;

namespace MarionGI.Application.Interfaces.Rapports;

public interface IRapportPdfService
{
    // Génération générique des rapports.
    byte[] GenererRapportPdf(
        string typeRapport,
        string titreRapport,
        JsonElement donneesBrutes);

    // Génération spécialisée du rapport de rentabilité.
    byte[] GenererRapportRentabilitePdf(
        RapportRentabiliteDto rapport);

    // Génération spécialisée du rapport d'état locatif.
    byte[] GenererRapportEtatLocatifPdf(
        RapportEtatLocatifDto rapport);

    // Génération spécialisée du rapport d'occupation et de vacance.
    byte[] GenererRapportOccupationVacancePdf(
        RapportOccupationVacanceDto rapport);

    byte[] GenererRapportEncaissementRecouvrementPdf(
    RapportEncaissementRecouvrementDto rapport);

    // Génération spécialisée du rapport de maintenance et d'interventions.
    byte[] GenererRapportMaintenancePdf(
    RapportMaintenanceDto rapport);

    byte[] GenererRapportPatrimoinePdf(
    RapportPatrimoineDto rapport);

    // Génération spécialisée du rapport de résultat fiscal.
    byte[] GenererRapportResultatFiscalPdf(
        RapportResultatFiscalDto rapport);
}
