
export interface ContratPatrimoineDto {
  contratId: string;
  reference: string;

  locataireNom: string;
  locatairePrenom: string;
  locataireTelephone: string;
  locataireNomComplet: string;

  dateDebut: string;
  dateFin: string | null;
  dateResiliation: string | null;

  montantLoyer: number;
  montantChargesLocatives: number;
  montantCaution: number;

  statut: number;
  libelleStatut: string;

  nombreJoursAvantExpiration: number | null;
}

export interface UnitePatrimoineDto {
  uniteId: string;
  reference: string;
  typeUnite: string;
  superficie: number;

  statut: number;
  libelleStatut: string;

  estLouee: boolean;
  aUnContratEnAttente: boolean;

  loyerPotentiel: number;
  chargesPotentielles: number;

  nombreJoursVacance: number | null;

  contratActif: ContratPatrimoineDto | null;
  dernierContratInactif: ContratPatrimoineDto | null;
}

export interface BienPatrimoineDto {
  bienId: string;
  reference: string;
  nom: string;
  type: string;
  adresse: string;
  ville: string;
  quartier: string;
  superficie: number;

  nombreUnites: number;
  nombreLouees: number;
  nombreDisponibles: number;
  nombreReservees: number;
  nombreEnTravaux: number;

  tauxOccupation: number;

  totalLoyersMensuels: number;
  totalChargesMensuelles: number;
  totalCautions: number;

  totalLoyersPotentiels: number;
  totalChargesPotentielles: number;

  unites: UnitePatrimoineDto[];
}

export interface SynthesePatrimoineDto {
  nombreBiens: number;
  nombreUnites: number;

  nombreLouees: number;
  nombreDisponibles: number;
  nombreReservees: number;
  nombreEnTravaux: number;

  nombreSansHistorique: number;

  nombreContratsActifs: number;
  nombreContratsExpires: number;
  nombreContratsResilies: number;
  nombreContratsEnAttente: number;

  tauxOccupation: number;

  totalLoyersMensuels: number;
  totalChargesMensuelles: number;
  totalCautions: number;

  totalLoyersPotentiels: number;
  totalChargesPotentielles: number;
}

export interface RapportPatrimoineDto {
  dateReference: string;
  synthese: SynthesePatrimoineDto;
  biens: BienPatrimoineDto[];
}
