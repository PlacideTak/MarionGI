
export interface CautionContratDto {
  contratId: string;
  statutContrat: number;
  montantCautionPrevu: number;
  montantCautionEncaissee: number;
  totalRetenu: number;
  totalRembourse: number;
  soldeDisponible: number;
}

export interface RetenueCautionDto {
  id: string;
  contratId: string;
  montantRetenu: number;
  dateRetenue: string;
  motif: string;
  description: string | null;
  cheminJustificatif: string | null;
  observations: string | null;
}

export interface RemboursementCautionDto {
  id: string;
  contratId: string;
  montantRembourse: number;
  dateRemboursement: string;
  modePaiement: number;
  referencePaiement: string | null;
  cheminJustificatif: string | null;
  observations: string | null;
}

export interface RetenueCautionRequest {
  contratId: string;
  montantRetenu: number;
  dateRetenue: string;
  motif: string;
  description?: string | null;
  cheminJustificatif?: string | null;
  observations?: string | null;
}

export interface RemboursementCautionRequest {
  contratId: string;
  montantRembourse: number;
  dateRemboursement: string;
  modePaiement: number;
  referencePaiement?: string | null;
  cheminJustificatif?: string | null;
  observations?: string | null;
}
