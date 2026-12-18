import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment.development';

import {
  ReglementFiscalDto,
  CreerReglementFiscalRequest,
  RejeterReglementFiscalRequest,
  SoldeReglementFiscalDto
} from '../models/reglement-fiscal.model';

@Injectable({
  providedIn: 'root'
})
export class ReglementFiscalService {

  private readonly apiUrl =
    `${environment.apiUrl}/ReglementsFiscaux`;

  constructor(
    private readonly http: HttpClient
  ) {}

  // ============================================================
  // RÉCUPÉRER UN RÈGLEMENT
  // ============================================================

  getById(id: string): Observable<ReglementFiscalDto> {
    return this.http.get<ReglementFiscalDto>(
      `${this.apiUrl}/${id}`
    );
  }

  // ============================================================
  // RÉCUPÉRER LES RÈGLEMENTS D'UNE DÉCLARATION
  // ============================================================

  getByDeclaration(
    declarationId: string
  ): Observable<ReglementFiscalDto[]> {
    return this.http.get<ReglementFiscalDto[]>(
      `${this.apiUrl}/declaration/${declarationId}`
    );
  }

  // ============================================================
  // RÉCUPÉRER TOUS LES RÈGLEMENTS DE LA SOCIÉTÉ
  // ============================================================

  getBySociete(): Observable<ReglementFiscalDto[]> {
    return this.http.get<ReglementFiscalDto[]>(
      `${this.apiUrl}/societe`
    );
  }

  // ============================================================
  // ENREGISTRER UN RÈGLEMENT
  // ============================================================

  enregistrer(
    request: CreerReglementFiscalRequest
  ): Observable<ReglementFiscalDto> {
    return this.http.post<ReglementFiscalDto>(
      this.apiUrl,
      request
    );
  }

  // ============================================================
  // CONFIRMER UN RÈGLEMENT
  // ============================================================

  confirmer(id: string): Observable<ReglementFiscalDto> {
    return this.http.put<ReglementFiscalDto>(
      `${this.apiUrl}/${id}/confirmer`,
      {}
    );
  }

  // ============================================================
  // REJETER UN RÈGLEMENT
  // ============================================================

  rejeter(
    id: string,
    motif: string
  ): Observable<ReglementFiscalDto> {

    const request: RejeterReglementFiscalRequest = {
      motif
    };

    return this.http.put<ReglementFiscalDto>(
      `${this.apiUrl}/${id}/rejeter`,
      request
    );
  }

  // ============================================================
  // ANNULER UN RÈGLEMENT
  // ============================================================

  annuler(id: string): Observable<ReglementFiscalDto> {
    return this.http.put<ReglementFiscalDto>(
      `${this.apiUrl}/${id}/annuler`,
      {}
    );
  }

  // ============================================================
  // CONSULTER LE SOLDE RESTANT D'UNE DÉCLARATION
  // ============================================================

  getSoldeRestant(
    declarationId: string
  ): Observable<SoldeReglementFiscalDto> {
    return this.http.get<SoldeReglementFiscalDto>(
      `${this.apiUrl}/declaration/${declarationId}/solde`
    );
  }
}
