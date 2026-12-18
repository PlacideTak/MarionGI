
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment.development';

import {
  CautionContratDto,
  RetenueCautionDto,
  RemboursementCautionDto,
  RetenueCautionRequest,
  RemboursementCautionRequest
} from '../models/caution.model';

@Injectable({
  providedIn: 'root'
})
export class CautionService {

  private readonly apiUrl = environment.apiUrl;

  private readonly cautionUrl =
    `${this.apiUrl}/CautionContrat`;

  private readonly retenuesUrl =
    `${this.apiUrl}/RetenuesCaution`;

  private readonly remboursementsUrl =
    `${this.apiUrl}/RemboursementsCaution`;

  constructor(
    private readonly http: HttpClient
  ) {}

  // ============================================================
  // SITUATION DE LA CAUTION
  // ============================================================

  getSituation(contratId: string): Observable<CautionContratDto> {
    return this.http.get<CautionContratDto>(
      `${this.cautionUrl}/contrat/${contratId}`
    );
  }

  // ============================================================
  // HISTORIQUE DES RETENUES
  // ============================================================

  getRetenues(contratId: string): Observable<RetenueCautionDto[]> {
    return this.http.get<RetenueCautionDto[]>(
      `${this.retenuesUrl}/contrat/${contratId}`
    );
  }

  // ============================================================
  // ENREGISTRER UNE RETENUE
  // ============================================================

  enregistrerRetenue(
    request: RetenueCautionRequest
  ): Observable<RetenueCautionDto> {
    return this.http.post<RetenueCautionDto>(
      this.retenuesUrl,
      request
    );
  }

  // ============================================================
  // HISTORIQUE DES REMBOURSEMENTS
  // ============================================================

  getRemboursements(
    contratId: string
  ): Observable<RemboursementCautionDto[]> {
    return this.http.get<RemboursementCautionDto[]>(
      `${this.remboursementsUrl}/contrat/${contratId}`
    );
  }

  // ============================================================
  // ENREGISTRER UN REMBOURSEMENT
  // ============================================================

  enregistrerRemboursement(
    request: RemboursementCautionRequest
  ): Observable<RemboursementCautionDto> {
    return this.http.post<RemboursementCautionDto>(
      this.remboursementsUrl,
      request
    );
  }
}
