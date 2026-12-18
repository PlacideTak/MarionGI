
import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';

// PrimeNG
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { DialogModule } from 'primeng/dialog';
import { MessageService } from 'primeng/api';

// Services
import { ContratsService } from '../services/contrats.service';
import { CautionService } from '../services/caution.service';
import { AuthService } from '../login/auth.service';

// Modèles
import {
  ContratDto,
  StatutContrat,
  ROLES
} from '../models/gestimmo.models';

import {
  CautionContratDto,
  RetenueCautionDto,
  RemboursementCautionDto,
  RetenueCautionRequest,
  RemboursementCautionRequest
} from '../models/caution.model';

interface ContratOption {
  label: string;
  value: string;
}

@Component({
  selector: 'app-cautions',
  standalone: true,

  imports: [
    CommonModule,
    FormsModule,
    TableModule,
    ButtonModule,
    SelectModule,
    TagModule,
    ToastModule,
    DialogModule
  ],

  providers: [
    MessageService
  ],

  templateUrl: './cautions.html',
  styleUrl: './cautions.scss'
})
export class Cautions implements OnInit {

  // ============================================================
  // DÉPENDANCES
  // ============================================================

  private readonly contratsService = inject(ContratsService);
  private readonly cautionService = inject(CautionService);
  private readonly authService = inject(AuthService);
  private readonly messageService = inject(MessageService);

  // ============================================================
  // DONNÉES
  // ============================================================

  contrats: ContratDto[] = [];

  contratsOptions: ContratOption[] = [];

  selectedContratId: string | null = null;

  situation: CautionContratDto | null = null;

  retenues: RetenueCautionDto[] = [];

  remboursements: RemboursementCautionDto[] = [];

  // ============================================================
  // ÉTATS
  // ============================================================

  loadingContrats = false;
  loadingSituation = false;
  enregistrementEnCours = false;

  // ============================================================
  // PERMISSIONS
  // ============================================================

  canManageCaution = false;

  // ============================================================
  // DIALOGUES
  // ============================================================

  dialogRetenueVisible = false;
  dialogRemboursementVisible = false;

  // ============================================================
  // FORMULAIRE RETENUE
  // ============================================================

  retenueForm = {
    montantRetenu: 0,
    dateRetenue: this.getDateLocale(),
    motif: '',
    description: '',
    observations: ''
  };

  // ============================================================
  // FORMULAIRE REMBOURSEMENT
  // ============================================================

  remboursementForm = {
    montantRembourse: 0,
    dateRemboursement: this.getDateLocale(),
    modePaiement: 1,
    referencePaiement: '',
    observations: ''
  };

  // ============================================================
  // MODES DE PAIEMENT
  // ============================================================

  modePaiementOptions = [
    { label: 'Orange Money', value: 1 },
    { label: 'MTN Mobile Money', value: 2 },
    { label: 'Espèces', value: 3 },
    { label: 'M2U', value: 4 },
    { label: 'Sara Money', value: 5 },
    { label: 'NotchPay', value: 6 }
  ];

  // ============================================================
  // INITIALISATION
  // ============================================================

  ngOnInit(): void {
    this.verifierPermissions();
    this.chargerContrats();
  }

  // ============================================================
  // PERMISSIONS
  // ============================================================

  private verifierPermissions(): void {
    this.canManageCaution = this.authService.hasRole([
      ROLES.Administrateur,
      ROLES.Admin,
      ROLES.Gestionnaire
    ]);
  }

  // ============================================================
  // CHARGEMENT DES CONTRATS
  // ============================================================

  chargerContrats(): void {
    this.loadingContrats = true;

    this.contratsService.getContrats().subscribe({
      next: (data: ContratDto[]) => {

        this.contrats = (Array.isArray(data) ? data : [])
          .filter(contrat =>
            Number(contrat.statut) === StatutContrat.Expire ||
            Number(contrat.statut) === StatutContrat.Resilie
          );

        this.contratsOptions = this.contrats.map(contrat => {

          const locataire = [
            contrat.locataire?.prenom ?? '',
            contrat.locataire?.nom ?? ''
          ].join(' ').trim();

          const unite = contrat.uniteLocative?.reference ?? '';
          const bien = contrat.uniteLocative?.bienReference ?? '';

          return {
            label: [
              contrat.reference,
              locataire,
              unite,
              bien
            ].filter(Boolean).join(' — '),

            value: contrat.id!
          };

        }).filter(option => !!option.value);

        this.loadingContrats = false;
      },

      error: (err: HttpErrorResponse) => {
        this.loadingContrats = false;
        this.traiterErreurHttp(err, 'chargement des contrats');
      }
    });
  }

  // ============================================================
  // SÉLECTION D'UN CONTRAT
  // ============================================================

  onContratChange(contratId: string | null): void {

    this.selectedContratId = contratId;

    this.situation = null;
    this.retenues = [];
    this.remboursements = [];

    if (!contratId) {
      return;
    }

    this.chargerDonneesContrat(contratId);
  }

  // ============================================================
  // CHARGEMENT DE LA SITUATION ET DES HISTORIQUES
  // ============================================================

  private chargerDonneesContrat(contratId: string): void {

    this.loadingSituation = true;

    forkJoin({
      situation: this.cautionService.getSituation(contratId),
      retenues: this.cautionService.getRetenues(contratId),
      remboursements: this.cautionService.getRemboursements(contratId)
    }).subscribe({

      next: (resultat) => {

        this.situation = resultat.situation;

        this.retenues = Array.isArray(resultat.retenues)
          ? resultat.retenues
          : [];

        this.remboursements = Array.isArray(resultat.remboursements)
          ? resultat.remboursements
          : [];

        this.loadingSituation = false;
      },

      error: (err: HttpErrorResponse) => {

        this.loadingSituation = false;

        this.traiterErreurHttp(
          err,
          'chargement de la situation de caution'
        );
      }
    });
  }

  // ============================================================
  // CONTRAT SÉLECTIONNÉ
  // ============================================================

  get contratSelectionne(): ContratDto | undefined {
    return this.contrats.find(
      contrat => contrat.id === this.selectedContratId
    );
  }

  // ============================================================
  // FORMATAGE DES MONTANTS
  // ============================================================

  formaterMontant(montant: number | null | undefined): string {

    return (montant ?? 0).toLocaleString('fr-FR', {
      minimumFractionDigits: 0,
      maximumFractionDigits: 0
    }) + ' FCFA';
  }

  // ============================================================
  // STATUT DU CONTRAT
  // ============================================================

  getStatutLabel(statut: number): string {

    switch (Number(statut)) {
      case StatutContrat.Expire:
        return 'Expiré';

      case StatutContrat.Resilie:
        return 'Résilié';

      default:
        return 'Inconnu';
    }
  }

  getStatutSeverity(
    statut: number
  ): 'success' | 'info' | 'warn' | 'danger' | undefined {

    switch (Number(statut)) {
      case StatutContrat.Expire:
        return 'warn';

      case StatutContrat.Resilie:
        return 'danger';

      default:
        return undefined;
    }
  }

  // ============================================================
  // MODES DE PAIEMENT
  // ============================================================

  getModePaiementLabel(mode: number): string {

    switch (Number(mode)) {
      case 1: return 'Orange Money';
      case 2: return 'MTN Mobile Money';
      case 3: return 'Espèces';
      case 4: return 'M2U';
      case 5: return 'Sara Money';
      case 6: return 'NotchPay';
      default: return 'Inconnu';
    }
  }

  // ============================================================
  // DATE LOCALE
  // ============================================================

  private getDateLocale(): string {

    const maintenant = new Date();

    const annee = maintenant.getFullYear();
    const mois = String(maintenant.getMonth() + 1).padStart(2, '0');
    const jour = String(maintenant.getDate()).padStart(2, '0');

    return `${annee}-${mois}-${jour}`;
  }

  // ============================================================
  // OUVERTURE DU FORMULAIRE DE RETENUE
  // ============================================================

  ouvrirFormulaireRetenue(): void {

    if (!this.situation || !this.selectedContratId) {
      return;
    }

    if (!this.canManageCaution || this.situation.soldeDisponible <= 0) {
      return;
    }

    this.retenueForm = {
      montantRetenu: 0,
      dateRetenue: this.getDateLocale(),
      motif: '',
      description: '',
      observations: ''
    };

    this.dialogRetenueVisible = true;
  }

  // ============================================================
  // OUVERTURE DU FORMULAIRE DE REMBOURSEMENT
  // ============================================================

  ouvrirFormulaireRemboursement(): void {

    if (!this.situation || !this.selectedContratId) {
      return;
    }

    if (!this.canManageCaution || this.situation.soldeDisponible <= 0) {
      return;
    }

    this.remboursementForm = {
      montantRembourse: 0,
      dateRemboursement: this.getDateLocale(),
      modePaiement: 1,
      referencePaiement: '',
      observations: ''
    };

    this.dialogRemboursementVisible = true;
  }

  // ============================================================
  // ENREGISTREMENT D'UNE RETENUE
  // ============================================================

  enregistrerRetenue(): void {

    if (!this.canManageCaution || !this.selectedContratId || !this.situation) {
      return;
    }

    const montant = Number(this.retenueForm.montantRetenu);

    if (!Number.isFinite(montant) || montant <= 0) {
      this.afficherAvertissement(
        'Le montant de la retenue doit être supérieur à zéro.'
      );
      return;
    }

    if (montant > this.situation.soldeDisponible) {
      this.afficherAvertissement(
        'Le montant dépasse le solde disponible de la caution.'
      );
      return;
    }

    if (!this.retenueForm.dateRetenue) {
      this.afficherAvertissement(
        'La date de la retenue est obligatoire.'
      );
      return;
    }

    const motif = this.retenueForm.motif.trim();

    if (!motif) {
      this.afficherAvertissement(
        'Le motif de la retenue est obligatoire.'
      );
      return;
    }

    const request: RetenueCautionRequest = {
      contratId: this.selectedContratId,
      montantRetenu: montant,
      dateRetenue: this.retenueForm.dateRetenue,
      motif,
      description: this.retenueForm.description.trim() || null,
      observations: this.retenueForm.observations.trim() || null
    };

    this.enregistrementEnCours = true;

    this.cautionService.enregistrerRetenue(request).subscribe({

      next: () => {

        this.enregistrementEnCours = false;
        this.dialogRetenueVisible = false;

        this.messageService.add({
          severity: 'success',
          summary: 'Retenue enregistrée',
          detail: 'La retenue de caution a été enregistrée avec succès.',
          life: 5000
        });

        this.chargerDonneesContrat(this.selectedContratId!);
      },

      error: (err: HttpErrorResponse) => {

        this.enregistrementEnCours = false;

        this.traiterErreurHttp(
          err,
          'enregistrement de la retenue'
        );
      }
    });
  }

  // ============================================================
  // ENREGISTREMENT D'UN REMBOURSEMENT
  // ============================================================

  enregistrerRemboursement(): void {

    if (!this.canManageCaution || !this.selectedContratId || !this.situation) {
      return;
    }

    const montant = Number(this.remboursementForm.montantRembourse);

    if (!Number.isFinite(montant) || montant <= 0) {
      this.afficherAvertissement(
        'Le montant du remboursement doit être supérieur à zéro.'
      );
      return;
    }

    if (montant > this.situation.soldeDisponible) {
      this.afficherAvertissement(
        'Le montant dépasse le solde disponible de la caution.'
      );
      return;
    }

    if (!this.remboursementForm.dateRemboursement) {
      this.afficherAvertissement(
        'La date du remboursement est obligatoire.'
      );
      return;
    }

    if (!this.modePaiementOptions.some(
      option => option.value === Number(this.remboursementForm.modePaiement)
    )) {
      this.afficherAvertissement(
        'Veuillez sélectionner un mode de paiement valide.'
      );
      return;
    }

    const request: RemboursementCautionRequest = {
      contratId: this.selectedContratId,
      montantRembourse: montant,
      dateRemboursement: this.remboursementForm.dateRemboursement,
      modePaiement: Number(this.remboursementForm.modePaiement),
      referencePaiement:
        this.remboursementForm.referencePaiement.trim() || null,
      observations:
        this.remboursementForm.observations.trim() || null
    };

    this.enregistrementEnCours = true;

    this.cautionService.enregistrerRemboursement(request).subscribe({

      next: () => {

        this.enregistrementEnCours = false;
        this.dialogRemboursementVisible = false;

        this.messageService.add({
          severity: 'success',
          summary: 'Remboursement enregistré',
          detail: 'Le remboursement de caution a été enregistré avec succès.',
          life: 5000
        });

        this.chargerDonneesContrat(this.selectedContratId!);
      },

      error: (err: HttpErrorResponse) => {

        this.enregistrementEnCours = false;

        this.traiterErreurHttp(
          err,
          'enregistrement du remboursement'
        );
      }
    });
  }

  // ============================================================
  // AVERTISSEMENT
  // ============================================================

  private afficherAvertissement(message: string): void {

    this.messageService.add({
      severity: 'warn',
      summary: 'Vérification nécessaire',
      detail: message,
      life: 5000
    });
  }

  // ============================================================
  // ACTUALISATION
  // ============================================================

  actualiser(): void {

    if (this.selectedContratId) {
      this.chargerDonneesContrat(this.selectedContratId);
    } else {
      this.chargerContrats();
    }
  }

  // ============================================================
  // GESTION DES ERREURS
  // ============================================================

  private traiterErreurHttp(
    err: HttpErrorResponse,
    action: string
  ): void {

    console.error(
      `Erreur lors du ${action} :`,
      err
    );

    let message = `Une erreur est survenue lors du ${action}.`;

    if (err.status === 401) {

      message = 'Votre session a expiré. Veuillez vous reconnecter.';

    } else if (err.status === 403) {

      message = 'Vous ne disposez pas des autorisations nécessaires.';

    } else if (typeof err.error === 'string' && err.error.trim()) {

      message = err.error;

    } else if (err.error?.message) {

      message = err.error.message;

    } else if (err.error?.detail) {

      message = err.error.detail;

    } else if (err.error?.title) {

      message = err.error.title;
    }

    this.messageService.add({

      severity: err.status === 400 ? 'warn' : 'error',

      summary: err.status === 403
        ? 'Accès refusé'
        : 'Erreur',

      detail: message,

      life: 6000
    });
  }
}
