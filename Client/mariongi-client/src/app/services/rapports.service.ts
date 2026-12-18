
import { Injectable, inject } from '@angular/core';

import {
  HttpClient,
  HttpParams
} from '@angular/common/http';

import { Observable } from 'rxjs';

import { environment } from '../../environments/environment.development';
import { RapportMaintenanceDto } from '../models/rapport-maintenance.model';
import { RapportPatrimoineDto } from '../models/rapport-patrimoine.model';
import { RapportResultatFiscalDto } from '../models/rapport-resultat-fiscal.model';

// ============================================================
// TYPES
// ============================================================

export interface EncaissementsGraphDto {
  labels: string[];
  datasets: number[];
}


export interface AlerteRapportDto {
  id: string;
  titre: string;
  message: string;
  severite: 'danger' | 'warning' | 'info';
  type: string;
  contratId?: string;
  uniteReference?: string;
  bienNom?: string;
  dateFin?: string;
  joursDepuisExpiration?: number;
  joursAvantExpiration?: number;
  montantLoyer?: number;
  montantPaye?: number;
  solde?: number;
  dateLimite?: string;
  joursDeRetard?: number;
}


export interface DerniereUniteDto {
  id: string;
  reference: string;
  type: number;
  superficie: number;
  loyer: number;
  statut: number;
  dateCreation: string;
  bien: {
    id: string;
    reference: string;
    nom: string;
  };
}


export interface ImpayeDto {
  contratId: string;
  uniteReference: string;
  bienNom: string;
  bienReference: string;
  locataireNom: string;
  locataireTelephone: string;
  montantLoyer: number;
  montantPaye: number;
  solde: number;
  delaiToleranceJours: number;
  dateLimite: string;
  joursDeRetard: number;
}


// ============================================================
// DASHBOARD KPI
// ============================================================

export interface DashboardKpiDto {
  totalBiens: number;
  totalUnites: number;
  unitesLouees: number;
  unitesDisponibles: number;
  tauxOccupation: number;
  encaissementsMois: number;
  encaissementsGraph: EncaissementsGraphDto;
  contratsActifs: number;
  contratsExpires: number;
  nombreImpayes: number;
  montantImpayes: number;
  alertes: AlerteRapportDto[];
  impayes: ImpayeDto[];
  dernieresUnites: DerniereUniteDto[];
}


// ============================================================
// ENCAISSEMENTS PAR MODE
// ============================================================

export interface EncaissementDetailDto {
  id: string;
  datePaiement: string;
  montant: number;
  modePaiement: string;
  uniteReference: string;
  bienNom: string;
  bienReference: string;
  locataireNom: string;
}


export interface EncaissementParModeDto {
  modePaiement: string;
  totalRecette: number;
  nombreTransactions: number;
  details: EncaissementDetailDto[];
}


export interface EncaissementsParModeResponseDto {
  dateDebut?: string;
  dateFin?: string;
  total: number;
  nombreTransactions: number;
  parMode: EncaissementParModeDto[];
}


// ============================================================
// HISTORIQUE LOCATAIRE
// ============================================================

export interface HistoriquePaiementDto {
  id: string;
  datePaiement: string;
  montant: number;
  statut: string;
  modePaiement: string;
  numeroQuittance: string;
  uniteReference: string;
  bienNom: string;
  bienReference: string;
}


export interface HistoriqueLocataireDto {
  locataire: {
    id: string;
    prenom: string;
    nom: string;
    email?: string;
    telephone?: string;
  };
  totalVersements: number;
  nombrePaiements: number;
  historique: HistoriquePaiementDto[];
}


// ============================================================
// RAPPORT CONTRATS
// ============================================================

export interface RapportContratDto {
  id: string;

  uniteReference: string;

  bienNom: string;
  bienReference: string;
  bienAdresse: string;

  locataireNom: string;

  dateDebut: string;
  dateFin: string;
  dateResiliation: string | null;

  montantLoyer: number;
  montantCaution: number;

  statutContrat: string;

  estResilie: boolean;
  estExpire: boolean;

  joursAvantExpiration: number;
  joursDepuisExpiration: number;

  delaiJoursTolerance: number;
}


// ============================================================
// RAPPORT IMPAYÉS
// ============================================================

export interface RapportImpayesResponseDto {
  nombreImpayes: number;
  montantTotalImpayes: number;
  impayes: ImpayeDto[];
}


// ============================================================
// RAPPORT DE RENTABILITÉ
// ============================================================

export interface VentilationChargeRentabiliteDto {
  typeCharge: number;
  montantEngage: number;
  montantPaye: number;
  nombreDepenses: number;
}


export interface RentabiliteBienDto {
  bienImmobilierId: string;
  reference: string;
  nom: string;
  ville: string;
  quartier: string;

  totalLoyersEncaisse: number;
  totalChargesLocativesEncaisse: number;
  totalCautionsEncaisse: number;
  totalAutresEncaissements: number;

  totalDepensesEngagees: number;
  totalDepensesPayees: number;
  totalFraisTransaction: number;

  resultatNetOperationnel: number;

  valeurAcquisition: number | null;
  valeurEstimee: number | null;
  rendementSurAcquisition: number | null;
  rendementSurValeurEstimee: number | null;

  nombreUnites: number;
  nombreUnitesOccupees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesEnTravaux: number;
  tauxOccupation: number;

  resultatOperationnelTresorerie: number;
  resultatOperationnelEngage: number;

  ventilationCharges: VentilationChargeRentabiliteDto[];
}


export interface SyntheseRentabiliteDto {
  totalLoyersEncaisse: number;
  totalChargesLocativesEncaisse: number;
  totalCautionsEncaisse: number;
  totalAutresEncaissements: number;
  totalDepensesEngagees: number;
  totalDepensesPayees: number;
  totalFraisTransaction: number;
  resultatNetOperationnel: number;

  nombreBiens: number;
  nombreUnites: number;
  nombreUnitesOccupees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesEnTravaux: number;
  tauxOccupation: number;

  resultatOperationnelTresorerie: number;
  resultatOperationnelEngage: number;
}


export interface RapportRentabiliteDto {
  dateDebut: string;
  dateFin: string;
  synthese: SyntheseRentabiliteDto;
  biens: RentabiliteBienDto[];
}


// ============================================================
// RAPPORT D'ÉTAT LOCATIF
// ============================================================

export interface UniteEtatLocatifDto {
  uniteLocativeId: string;
  reference: string;
  typeUnite: string;
  superficie: number;
  nombrePieces: number | null;
  etage: number | null;
  statut: string;
  estLouee: boolean;
  estEnAnomalie: boolean;
  descriptionAnomalie: string | null;
  loyerMensuelPotentiel: number;
  chargesLocativesMensuellesPotentielles: number;
  contratId: string | null;
  referenceContrat: string | null;
  locataireId: string | null;
  nomLocataire: string | null;
  dateDebutContrat: string | null;
  dateFinContrat: string | null;
  dateResiliation: string | null;
  loyerMensuelContractuel: number | null;
  chargesLocativesMensuellesContractuelles: number | null;
}


export interface BienEtatLocatifDto {
  bienImmobilierId: string;
  reference: string;
  nom: string;
  adresse: string;
  ville: string;
  quartier: string;
  typeBien: string;
  nombreUnites: number;
  nombreUnitesLouees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesReservees: number;
  nombreUnitesEnTravaux: number;
  nombreAnomalies: number;
  tauxOccupation: number;
  totalLoyersMensuelsContractuels: number;
  totalChargesLocativesMensuellesContractuelles: number;
  totalLoyersMensuelsPotentiels: number;
  totalChargesLocativesMensuellesPotentielles: number;
  unites: UniteEtatLocatifDto[];
}


export interface RapportEtatLocatifDto {
  dateRapport: string;
  nombreBiens: number;
  nombreUnites: number;
  nombreUnitesLouees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesReservees: number;
  nombreUnitesEnTravaux: number;
  nombreAnomalies: number;
  tauxOccupation: number;
  totalLoyersMensuelsContractuels: number;
  totalChargesLocativesMensuellesContractuelles: number;
  totalLoyersMensuelsPotentiels: number;
  totalChargesLocativesMensuellesPotentielles: number;
  biens: BienEtatLocatifDto[];
}

// ============================================================
// RAPPORT DES CHARGES ET DÉPENSES IMMOBILIÈRES
// ============================================================

export interface SyntheseChargesBiensDto {
  totalDepenses: number;
  totalDepensesPayees: number;
  totalDepensesImpayees: number;
  nombreDepenses: number;
  nombreDepensesPayees: number;
  nombreDepensesImpayees: number;
}


export interface RepartitionCategorieChargeDto {
  categorie: string;
  montantTotal: number;
  nombreDepenses: number;
  pourcentage: number;
}


export interface EvolutionMensuelleChargesDto {
  annee: number;
  mois: number;
  libelleMois: string;
  montantTotal: number;
  montantPaye: number;
  montantImpaye: number;
}


export interface ComparaisonChargesBienDto {
  bienImmobilierId: string;
  referenceBien: string;
  nomBien: string;
  montantTotal: number;
  montantPaye: number;
  montantImpaye: number;
  nombreDepenses: number;
}


export interface DetailChargeBienDto {
  id: string;

  bienImmobilierId: string;
  referenceBien: string;
  nomBien: string;

  uniteLocativeId: string | null;
  referenceUnite: string | null;

  dateDepense: string;

  typeCharge: number;
  categorie: string;
  description: string;

  nomFournisseur: string | null;

  montantTTC: number;

  // Nouveau : montant réellement payé.
  montantPaye: number;

  // Nouveau : solde restant à payer.
  montantImpaye: number;

  // Date du dernier paiement.
  datePaiement: string | null;

  // Dépense intégralement réglée.
  estPayee: boolean;
}

export interface RapportChargesBiensDto {
  dateDebut: string;
  dateFin: string;
  synthese: SyntheseChargesBiensDto;
  repartitionCategories: RepartitionCategorieChargeDto[];
  evolutionMensuelle: EvolutionMensuelleChargesDto[];
  comparaisonBiens: ComparaisonChargesBienDto[];
  depenses: DetailChargeBienDto[];
}

// ============================================================
// RAPPORT OCCUPATION ET VACANCE LOCATIVE
// ============================================================

export interface SyntheseOccupationDto {
  nombreTotalUnites: number;
  nombreUnitesLouees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesReservees: number;
  nombreUnitesEnTravaux: number;
  nombreUnitesExploitables: number;
  tauxOccupationActuel: number;
  tauxVacanceActuel: number;
  tauxOccupationMoyenPeriode: number;
  potentielLocatifMensuel: number;
}

export interface RepartitionOccupationDto {
  statut: number;
  libelle: string;
  nombreUnites: number;
  pourcentage: number;
}

export interface EvolutionOccupationMensuelleDto {
  annee: number;
  mois: number;
  libelleMois: string;
  nombreUnitesExploitablesMoyen: number;
  nombreUnitesOccupeesMoyen: number;
  tauxOccupation: number;
  tauxVacance: number;
}

export interface OccupationBienDto {
  bienImmobilierId: string;
  referenceBien: string;
  nomBien: string;
  nombreTotalUnites: number;
  nombreUnitesLouees: number;
  nombreUnitesDisponibles: number;
  nombreUnitesReservees: number;
  nombreUnitesEnTravaux: number;
  tauxOccupation: number;
  potentielLocatifMensuel: number;
}

export interface UniteVacanteDto {
  uniteLocativeId: string;
  bienImmobilierId: string;
  nomBien: string;
  referenceBien: string;
  referenceUnite: string;
  typeUnite: number;
  statut: number;
  dateDebutVacance: string | null;
  nombreJoursVacance: number | null;
  dateFinDernierContrat: string | null;
  loyerMensuelPotentiel: number;
}

export interface RapportOccupationVacanceDto {
  dateDebut: string;
  dateFin: string;
  dateGeneration: string;
  bienImmobilierId: string | null;
  synthese: SyntheseOccupationDto;
  repartitionStatuts: RepartitionOccupationDto[];
  evolutionMensuelle: EvolutionOccupationMensuelleDto[];
  biens: OccupationBienDto[];
  unitesVacantes: UniteVacanteDto[];
}

// ============================================================
// RAPPORT D'ENCAISSEMENT ET DE RECOUVREMENT
// ============================================================

export interface SyntheseRecouvrementDto {
  nombreEcheances: number;
  nombreEcheancesReglees: number;
  nombreEcheancesPartiellementReglees: number;
  nombreEcheancesImpayees: number;

  totalLoyersExigibles: number;
  totalChargesExigibles: number;
  totalExigible: number;

  totalLoyersEncaisses: number;
  totalChargesEncaissees: number;
  totalEncaisse: number;

  totalResteARecouvrer: number;
  tauxRecouvrement: number;

  totalEnRetard: number;
  nombreEcheancesEnRetard: number;
}

export interface RecouvrementBienDto {
  bienImmobilierId: string;
  referenceBien: string;
  nomBien: string;

  nombreEcheances: number;

  totalExigible: number;
  totalEncaisse: number;
  resteARecouvrer: number;
  tauxRecouvrement: number;

  nombreEcheancesEnRetard: number;
}

export interface EcheanceRecouvrementDto {
  contratId: string;
  referenceContrat: string;

  locataireId: string;
  nomLocataire: string;

  bienImmobilierId: string;
  nomBien: string;

  uniteLocativeId: string;
  referenceUnite: string;

  dateDebutPeriode: string;
  dateFinPeriode: string;
  dateExigibilite: string;

  loyerExigible: number;
  chargesExigibles: number;
  totalExigible: number;

  loyerEncaisse: number;
  chargesEncaissees: number;
  totalEncaisse: number;

  resteARecouvrer: number;

  joursRetard: number;
  estEnRetard: boolean;

  statut: number;
}

export interface EvolutionRecouvrementMensuelDto {
  annee: number;
  mois: number;
  libelle: string;

  totalExigible: number;
  totalEncaisse: number;
  resteARecouvrer: number;
  tauxRecouvrement: number;
}

export interface RapportEncaissementRecouvrementDto {
  dateDebut: string;
  dateFin: string;
  dateGeneration: string;

  synthese: SyntheseRecouvrementDto;

  biens: RecouvrementBienDto[];

  evolutionMensuelle: EvolutionRecouvrementMensuelDto[];

  echeances: EcheanceRecouvrementDto[];
}

// ============================================================
// SERVICE
// ============================================================

@Injectable({
  providedIn: 'root'
})
export class RapportsService {

  private readonly http = inject(HttpClient);

  private readonly apiUrl =
    `${environment.apiUrl}/Rapports`;

  private readonly apiUrlRentabilite =
    `${environment.apiUrl}/RapportRentabilite`;

  private readonly apiUrlEtatLocatif =
    `${environment.apiUrl}/RapportEtatLocatif`;

  private readonly apiUrlOccupationVacance =
  `${environment.apiUrl}/RapportOccupationVacance`;

  private readonly apiUrlMaintenance =
  `${environment.apiUrl}/RapportMaintenance`;

  private readonly apiUrlPatrimoine =
  `${environment.apiUrl}/RapportPatrimoine`;

  private readonly apiUrlResultatFiscal =
  `${environment.apiUrl}/RapportResultatFiscal`;

  // ==========================================================
  // 1. DASHBOARD KPI
  // ==========================================================

  getDashboardKpi():
    Observable<DashboardKpiDto> {

    return this.http.get<DashboardKpiDto>(
      `${this.apiUrl}/dashboard-kpi`
    );
  }



telechargerRapportMaintenancePdf(
  dateDebut: string,
  dateFin: string
): Observable<Blob> {

  const params = new HttpParams()
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get(
    `${this.apiUrlMaintenance}/pdf`,
    {
      params,
      responseType: 'blob'
    }
  );
}


  // ==========================================================
  // 2. ENCAISSEMENTS PAR MODE
  // ==========================================================

  getEncaissementsParMode(
    dateDebut?: string,
    dateFin?: string
  ): Observable<EncaissementsParModeResponseDto> {

    let params = new HttpParams();

    if (dateDebut) {
      params = params.set('dateDebut', dateDebut);
    }

    if (dateFin) {
      params = params.set('dateFin', dateFin);
    }

    return this.http.get<EncaissementsParModeResponseDto>(
      `${this.apiUrl}/encaissements-par-mode`,
      { params }
    );
  }


  // ==========================================================
  // 3. HISTORIQUE LOCATAIRE
  // ==========================================================

  getHistoriquePaiementsLocataire(
    locataireId: string
  ): Observable<HistoriqueLocataireDto> {

    return this.http.get<HistoriqueLocataireDto>(
      `${this.apiUrl}/historique-locataire/${locataireId}`
    );
  }


  // ==========================================================
  // 4. RAPPORT CONTRATS
  // ==========================================================

  getRapportContrats(
    statut?: string
  ): Observable<RapportContratDto[]> {

    let params = new HttpParams();

    if (statut) {
      params = params.set('statut', statut);
    }

    return this.http.get<RapportContratDto[]>(
      `${this.apiUrl}/contrats`,
      { params }
    );
  }


  // ==========================================================
  // 5. RAPPORT IMPAYÉS
  // ==========================================================

  getRapportImpayes():
    Observable<RapportImpayesResponseDto> {

    return this.http.get<RapportImpayesResponseDto>(
      `${this.apiUrl}/impayes`
    );
  }

  // ==========================================================
  // 6. RAPPORT DES CHARGES ET DÉPENSES IMMOBILIÈRES
  // ==========================================================

  getRapportChargesBiens(
    dateDebut?: string,
    dateFin?: string,
    bienImmobilierId?: string,
    typeCharge?: number,
    statutPaiement?: 'Tous' | 'Payees' | 'Impayees'
  ): Observable<RapportChargesBiensDto> {

    let params = new HttpParams();

    if (dateDebut) {
      params = params.set('dateDebut', dateDebut);
    }

    if (dateFin) {
      params = params.set('dateFin', dateFin);
    }

    if (bienImmobilierId) {
      params = params.set(
        'bienImmobilierId',
        bienImmobilierId
      );
    }

    if (typeCharge !== undefined && typeCharge !== null) {
      params = params.set(
        'typeCharge',
        typeCharge.toString()
      );
    }

    if (statutPaiement) {
      params = params.set(
        'statutPaiement',
        statutPaiement
      );
    }

    return this.http.get<RapportChargesBiensDto>(
      `${this.apiUrl}/charges-biens`,
      { params }
    );
  }
  
  // ==========================================================
  // 6. RAPPORT D'UNE SOCIÉTÉ
  // ==========================================================

  getRapportSociete(
    societeId: string
  ): Observable<any> {

    return this.http.get<any>(
      `${this.apiUrl}/societe/${societeId}`
    );
  }


  // ==========================================================
  // 7. RAPPORT D'UN BIEN
  // ==========================================================

  getRapportBien(
    bienImmobilierId: string
  ): Observable<any> {

    return this.http.get<any>(
      `${this.apiUrl}/bien/${bienImmobilierId}`
    );
  }


  // ==========================================================
  // 8. RAPPORT D'UNE UNITÉ
  // ==========================================================

  getRapportUnite(
    uniteLocativeId: string
  ): Observable<any> {

    return this.http.get<any>(
      `${this.apiUrl}/unite/${uniteLocativeId}`
    );
  }


  // ==========================================================
  // 9. RAPPORT DE RENTABILITÉ - DONNÉES JSON
  // ==========================================================

  getRapportRentabilite(
    dateDebut: string,
    dateFin: string
  ): Observable<RapportRentabiliteDto> {

    const params = new HttpParams()
      .set('dateDebut', dateDebut)
      .set('dateFin', dateFin);

    return this.http.get<RapportRentabiliteDto>(
      `${this.apiUrlRentabilite}/donnees`,
      { params }
    );
  }


  // ==========================================================
  // 10. TÉLÉCHARGEMENT DU PDF DE RENTABILITÉ
  // ==========================================================

  telechargerRapportRentabilitePdf(
    dateDebut: string,
    dateFin: string
  ): Observable<Blob> {

    const params = new HttpParams()
      .set('dateDebut', dateDebut)
      .set('dateFin', dateFin);

    return this.http.get(
      this.apiUrlRentabilite,
      {
        params,
        responseType: 'blob'
      }
    );
  }


  // ==========================================================
  // 11. RAPPORT D'ÉTAT LOCATIF - DONNÉES JSON
  // ==========================================================

  getRapportEtatLocatif(
    dateRapport: string
  ): Observable<RapportEtatLocatifDto> {

    const params = new HttpParams()
      .set('dateRapport', dateRapport);

    return this.http.get<RapportEtatLocatifDto>(
      `${this.apiUrlEtatLocatif}/donnees`,
      { params }
    );
  }

  // ==========================================================
// 13. RAPPORT OCCUPATION ET VACANCE LOCATIVE
// ==========================================================

getRapportOccupationVacance(
  dateDebut: string,
  dateFin: string,
  bienImmobilierId?: string
): Observable<RapportOccupationVacanceDto> {

  let params = new HttpParams()
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  if (bienImmobilierId) {
    params = params.set(
      'bienImmobilierId',
      bienImmobilierId
    );
  }

  return this.http.get<RapportOccupationVacanceDto>(
    this.apiUrlOccupationVacance,
    { params }
  );
}

  // ==========================================================
  // 12. TÉLÉCHARGEMENT DU PDF DE L'ÉTAT LOCATIF
  // ==========================================================

  telechargerRapportEtatLocatifPdf(
    dateRapport: string
  ): Observable<Blob> {

    const params = new HttpParams()
      .set('dateRapport', dateRapport);

    return this.http.get(
      `${this.apiUrlEtatLocatif}/pdf`,
      {
        params,
        responseType: 'blob'
      }
    );
  }
  // ==========================================================
  // 13. EXPORT PDF GÉNÉRIQUE
  // ==========================================================

  telechargerRapportPdf(
    typeRapport: string,
    titreRapport: string,
    donnees: unknown
  ): Observable<Blob> {

    const payload = {
      typeRapport,
      titreRapport,
      donnees
    };

    return this.http.post(
      `${this.apiUrl}/export-pdf`,
      payload,
      {
        responseType: 'blob'
      }
    );
  }

getRapportMaintenance(
  dateDebut: string,
  dateFin: string
): Observable<RapportMaintenanceDto> {

  const params = new HttpParams()
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get<RapportMaintenanceDto>(
    `${this.apiUrlMaintenance}/donnees`,
    { params }
  );
}


  // ==========================================================
  // RAPPORT DU PATRIMOINE IMMOBILIER - DONNÉES JSON
  // ==========================================================

  getRapportPatrimoine():
    Observable<RapportPatrimoineDto> {

    return this.http.get<RapportPatrimoineDto>(
      `${this.apiUrlPatrimoine}/donnees`
    );
  }

  // ==========================================================
  // RAPPORT DU RÉSULTAT IMMOBILIER APRÈS FISCALITÉ - JSON
  // ==========================================================

getRapportResultatFiscal(
  societeId: string,
  dateDebut: string,
  dateFin: string
): Observable<RapportResultatFiscalDto> {

  const params = new HttpParams()
    .set('societeId', societeId)
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get<RapportResultatFiscalDto>(
    `${this.apiUrlResultatFiscal}/donnees`,
    { params }
  );
}

  // ==========================================================
  // RAPPORT DU RÉSULTAT IMMOBILIER APRÈS FISCALITÉ - PDF
  // ==========================================================

telechargerRapportResultatFiscalPdf(
  societeId: string,
  dateDebut: string,
  dateFin: string
): Observable<Blob> {

  const params = new HttpParams()
    .set('societeId', societeId)
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get(
    `${this.apiUrlResultatFiscal}/pdf`,
    {
      params,
      responseType: 'blob'
    }
  );
}


  // ==========================================================
  // RAPPORT DU PATRIMOINE IMMOBILIER - PDF
  // ==========================================================

  telechargerRapportPatrimoinePdf():
    Observable<Blob> {

    return this.http.get(
      `${this.apiUrlPatrimoine}/pdf`,
      {
        responseType: 'blob'
      }
    );
  }


  // ============================================================
// RAPPORT D'ENCAISSEMENT ET DE RECOUVREMENT - PDF
// ============================================================

telechargerRapportEncaissementRecouvrementPdf(
  dateDebut: string,
  dateFin: string
): Observable<Blob> {

  const params = new HttpParams()
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get(
    `${this.apiUrl}/encaissement-recouvrement/pdf`,
    {
      params,
      responseType: 'blob'
    }
  );
}


obtenirRapportEncaissementRecouvrement(
  dateDebut: string,
  dateFin: string
): Observable<RapportEncaissementRecouvrementDto> {

  const params = new HttpParams()
    .set('dateDebut', dateDebut)
    .set('dateFin', dateFin);

  return this.http.get<RapportEncaissementRecouvrementDto>(
    `${this.apiUrl}/encaissement-recouvrement`,
    { params }
  );
}

}

