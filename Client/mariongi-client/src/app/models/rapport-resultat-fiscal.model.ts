
export interface ScenarioFiscalDto {
  modeDeduction: number;

  totalLoyersBruts: number;

  chargesReellesDeclarees: number;
  chargesReellesAdmissibles: number;

  chargesForfaitaires: number;
  chargesDeductibles: number;

  revenuNetFoncier: number;
  baseImposable: number;

  montantImpotPrincipal: number;

  tauxCac: number;
  montantCac: number;

  montantImpotRevenusFonciers: number;
  montantImpotProprieteFonciere: number;
  montantAutresImpots: number;

  totalFiscalite: number;
  resultatApresFiscalite: number;

  tauxEffectifFiscalite: number;
}

export interface RapportResultatFiscalDto {
  dateDebut: string;
  dateFin: string;

  societeId: string;
  nomProprietaire: string;

  totalLoyersEncaisses: number;
  totalChargesReelles: number;
  resultatAvantFiscalite: number;

  totalImpotProprieteFonciere: number;
  totalAutresImpots: number;

  scenarioForfait30: ScenarioFiscalDto;
  scenarioFraisReels: ScenarioFiscalDto;

  modeDeductionOfficiel: number | null;
  modeDeductionLePlusAvantageux: number | null;

  ecartImpotEntreScenarios: number;

  totalImpotsExigibles: number;
  totalImpotsPayes: number;
  totalImpotsRestantDus: number;

  dateGeneration: string;
}
