export interface RapportMaintenanceDto {
  dateDebut: string;
  dateFin: string;
  synthese: SyntheseMaintenanceDto;
  repartitionCategories: IncidentParCategorieDto[];
  repartitionPriorites: IncidentParPrioriteDto[];
  repartitionStatuts: IncidentParStatutDto[];
  incidentsParBien: IncidentParBienDto[];
  evolutionMensuelle: EvolutionMensuelleIncidentsDto[];
  interventions: AnalyseInterventionsDto;
  imputabilite: AnalyseImputabiliteDto;
}

export interface SyntheseMaintenanceDto {
  nombreIncidents: number;
  nombreOuverts: number;
  nombreEnCours: number;
  nombreEnAttenteValidation: number;
  nombreResolus: number;
  nombreClotures: number;
  nombreNonResolus: number;
  tauxResolution: number;
  coutEstimeTotal: number;
  totalDevis: number;
  totalFactures: number;
}

export interface IncidentParCategorieDto {
  categorie: string;
  nombreIncidents: number;
  pourcentage: number;
}

export interface IncidentParPrioriteDto {
  priorite: string;
  nombreIncidents: number;
  pourcentage: number;
}

export interface IncidentParStatutDto {
  statut: string;
  nombreIncidents: number;
  pourcentage: number;
}

export interface IncidentParBienDto {
  bienImmobilierId: string;
  nomBien: string;
  nombreIncidents: number;
  nombreResolus: number;
  nombreEnCours: number;
  coutEstime: number;
  totalDevis: number;
  totalFactures: number;
}

export interface EvolutionMensuelleIncidentsDto {
  annee: number;
  mois: number;
  libelleMois: string;
  nombreIncidents: number;
  nombreResolus: number;
  coutEstime: number;
  totalFactures: number;
}

export interface AnalyseInterventionsDto {
  nombrePrestatairesAffectes: number;
  nombreInterventionsAssignees: number;
  nombreInterventionsCommencees: number;
  nombreInterventionsTerminees: number;
  totalDevis: number;
  totalFactures: number;
  dureeMoyenneInterventionJours: number;
}

export interface AnalyseImputabiliteDto {
  nombreImputablesSociete: number;
  nombreImputablesLocataire: number;
  nombreIndetermines: number;
  pourcentageSociete: number;
  pourcentageLocataire: number;
  pourcentageIndetermine: number;
}
