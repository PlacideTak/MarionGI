using MarionGI.Domain.Enums;

namespace MarionGI.Application.Dtos.Rapports;

public class RapportResultatFiscalDto
{
    public DateTime DateDebut { get; set; }
    public DateTime DateFin { get; set; }

    public Guid SocieteId { get; set; }

    public string NomProprietaire { get; set; } = string.Empty;

    // Synthèse économique avant fiscalité.
    public decimal TotalLoyersEncaisses { get; set; }

    public decimal TotalChargesReelles { get; set; }

    public decimal ResultatAvantFiscalite { get; set; }

    // Impôts communs aux deux scénarios.
    public decimal TotalImpotProprieteFonciere { get; set; }

    public decimal TotalAutresImpots { get; set; }

    // Comparaison des deux méthodes de déduction.
    public ScenarioFiscalDto ScenarioForfait30 { get; set; } = new();

    public ScenarioFiscalDto ScenarioFraisReels { get; set; } = new();

    // Indique le scénario fiscal officiellement retenu.
    public ModeDeductionCharges? ModeDeductionOfficiel { get; set; }

    // Indique le scénario le plus avantageux selon
    // les calculs réalisés.
    public ModeDeductionCharges? ModeDeductionLePlusAvantageux { get; set; }

    // Différence entre les deux scénarios.
    public decimal EcartImpotEntreScenarios { get; set; }

    // Données de trésorerie fiscale réellement constatées.
    public decimal TotalImpotsExigibles { get; set; }

    public decimal TotalImpotsPayes { get; set; }

    public decimal TotalImpotsRestantDus { get; set; }

    // Date de génération du rapport.
    public DateTime DateGeneration { get; set; }
    public decimal ResultatApresFiscalite { get; set; }
}

