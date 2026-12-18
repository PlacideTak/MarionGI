export enum TypeReglementFiscal {
  Acompte = 1,
  PaiementPartiel = 2,
  Solde = 3,
  Regularisation = 4
}

export enum StatutReglementFiscal {
  EnAttente = 1,
  Confirme = 2,
  Rejete = 3,
  Annule = 4
}

export enum ModePaiement {
  OrangeMoney = 1,
  MtnMoney = 2,
  Especes = 3,
  M2u = 4,
  SaraMoney = 5,
  Notchpay = 6
}

export interface ReglementFiscalDto {
  id: string;
  declarationFiscaleId: string;
  anneeFiscale: number;
  typeImpot: number;
  typeReglement: TypeReglementFiscal;
  montant: number;
  datePaiement: string;
  dateConfirmation: string | null;
  modePaiement: ModePaiement;
  statut: StatutReglementFiscal;
  referencePaiement: string | null;
  referenceQuittance: string | null;
  cheminJustificatif: string | null;
  observations: string | null;
  enregistreParUtilisateurId: string | null;
  dateCreation: string;
}

export interface CreerReglementFiscalRequest {
  declarationFiscaleId: string;
  typeReglement: TypeReglementFiscal;
  montant: number;
  datePaiement: string;
  modePaiement: ModePaiement;
  referencePaiement?: string | null;
  referenceQuittance?: string | null;
  cheminJustificatif?: string | null;
  observations?: string | null;
  enregistreParUtilisateurId?: string | null;
}

export interface RejeterReglementFiscalRequest {
  motif: string;
}

export interface SoldeReglementFiscalDto {
  declarationFiscaleId: string;
  soldeRestant: number;
}
