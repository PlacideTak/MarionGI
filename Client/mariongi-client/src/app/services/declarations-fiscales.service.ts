
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment.development';

import {
  DeclarationFiscaleDto,
  DeclarationFiscaleRequest,
  BienDeclarationFiscaleDto,
  CalculFiscalResponse,
  DossierFiscalDto,
  DossierFiscalDetailDto,
  ModifierStatutDossierFiscalRequest,
  StatutDossierFiscal,
  CalculerDeclarationFiscaleRequest
} from '../models/gestimmo.models';

export interface MotifVerificationRequest {
  motif: string;
}

@Injectable({
  providedIn: 'root'
})
export class DeclarationsFiscalesService {

  private readonly apiUrl =
    `${environment.apiUrl}/DeclarationsFiscales`;

  private readonly dossiersUrl =
    `${environment.apiUrl}/DossiersFiscaux`;

  private readonly biensUrl =
    `${environment.apiUrl}/BiensImmobiliers`;

  constructor(
    private readonly http: HttpClient
  ) {}

  // ============================================================
  // LISTE DES DÉCLARATIONS
  // ============================================================

  getAll(): Observable<DeclarationFiscaleDto[]> {
    return this.http.get<DeclarationFiscaleDto[]>(this.apiUrl);
  }

  // ============================================================
  // DÉTAIL D'UNE DÉCLARATION
  // ============================================================

  getById(id: string): Observable<DeclarationFiscaleDto> {
    return this.http.get<DeclarationFiscaleDto>(
      `${this.apiUrl}/${id}`
    );
  }

  // ============================================================
  // CRÉATION
  // ============================================================

  create(request: DeclarationFiscaleRequest): Observable<unknown> {
    return this.http.post(this.apiUrl, request);
  }

  // ============================================================
  // MODIFICATION
  // ============================================================

  update(
    id: string,
    request: DeclarationFiscaleRequest
  ): Observable<void> {
    return this.http.put<void>(
      `${this.apiUrl}/${id}`,
      { ...request, id }
    );
  }

  // ============================================================
  // SUPPRESSION
  // ============================================================

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  // ============================================================
  // CALCUL FISCAL
  // ============================================================


calculer(
  id: string,
  confirmerPoursuite: boolean = false
): Observable<CalculFiscalResponse> {

  const request: CalculerDeclarationFiscaleRequest = {
    confirmerPoursuite
  };

  return this.http.post<CalculFiscalResponse>(
    `${this.apiUrl}/${id}/calculer`,
    request
  );
}


  // ============================================================
  // VÉRIFICATION FISCALE
  // ============================================================

  /**
   * Soumet une déclaration à la vérification.
   * POST : api/DeclarationsFiscales/{id}/soumettre-verification
   */
  soumettreVerification(id: string): Observable<void> {
    return this.http.post<void>(
      `${this.apiUrl}/${id}/soumettre-verification`,
      {}
    );
  }

  /**
   * Commence la vérification d'une déclaration.
   * POST : api/DeclarationsFiscales/{id}/commencer-verification
   */
  commencerVerification(id: string): Observable<void> {
    return this.http.post<void>(
      `${this.apiUrl}/${id}/commencer-verification`,
      {}
    );
  }

  /**
   * Demande un complément ou des corrections.
   * POST : api/DeclarationsFiscales/{id}/demander-complement
   */
  demanderComplement(
    id: string,
    motif: string
  ): Observable<void> {
    const request: MotifVerificationRequest = { motif };

    return this.http.post<void>(
      `${this.apiUrl}/${id}/demander-complement`,
      request
    );
  }

  /**
   * Valide une déclaration.
   * POST : api/DeclarationsFiscales/{id}/valider
   */
  validerDeclaration(id: string): Observable<void> {
    return this.http.post<void>(
      `${this.apiUrl}/${id}/valider`,
      {}
    );
  }

  /**
   * Rejette une déclaration.
   * POST : api/DeclarationsFiscales/{id}/rejeter
   */
  rejeterDeclaration(
    id: string,
    motif: string
  ): Observable<void> {
    const request: MotifVerificationRequest = { motif };

    return this.http.post<void>(
      `${this.apiUrl}/${id}/rejeter`,
      request
    );
  }

  // ============================================================
  // BIENS IMMOBILIERS
  // ============================================================

  getBiens(): Observable<BienDeclarationFiscaleDto[]> {
    return this.http.get<BienDeclarationFiscaleDto[]>(
      this.biensUrl
    );
  }

  // ============================================================
  // DOSSIERS FISCAUX
  // ============================================================

  getDossiers(): Observable<DossierFiscalDto[]> {
    return this.http.get<DossierFiscalDto[]>(this.dossiersUrl);
  }

  getDossierById(id: string): Observable<DossierFiscalDetailDto> {
    return this.http.get<DossierFiscalDetailDto>(
      `${this.dossiersUrl}/${id}`
    );
  }

  getDossierResume(id: string): Observable<DossierFiscalDto> {
    return this.http.get<DossierFiscalDto>(
      `${this.dossiersUrl}/${id}/resume`
    );
  }

  modifierStatutDossier(
    id: string,
    statut: StatutDossierFiscal
  ): Observable<DossierFiscalDto> {
    const request: ModifierStatutDossierFiscalRequest = {
      statut
    };

    return this.http.put<DossierFiscalDto>(
      `${this.dossiersUrl}/${id}/statut`,
      request
    );
  }
}
