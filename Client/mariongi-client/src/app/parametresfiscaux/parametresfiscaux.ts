
import { Component, OnInit, inject } from '@angular/core';

import {
  FormBuilder,
  FormGroup,
  Validators,
  ReactiveFormsModule,
  FormsModule
} from '@angular/forms';

import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';

// PrimeNG
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { InputNumberModule } from 'primeng/inputnumber';

import {
  MessageService,
  ConfirmationService
} from 'primeng/api';

import { ParametresFiscauxService }
  from '../services/parametres-fiscaux.service';

import { RegimesFiscauxService }
  from '../services/regimes-fiscaux.service';

import type {
  ParametreFiscalDto,
  CreerParametreFiscalRequest,
  ModifierParametreFiscalRequest,
  RegimeFiscalDto
} from '../models/gestimmo.models';

// ============================================================
// INTERFACES
// ============================================================

interface DropdownItem {
  label: string;
  value: number | string;
}

interface TypeParametreOption {
  label: string;
  value: number;
}

@Component({
  selector: 'app-parametres-fiscaux',
  standalone: true,

  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,

    TableModule,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TagModule,
    ToastModule,
    ConfirmDialogModule,
    TextareaModule,
    DatePickerModule,
    InputNumberModule
  ],

  providers: [
    MessageService,
    ConfirmationService
  ],

  templateUrl: './parametresfiscaux.html',
  styleUrl: './parametresfiscaux.scss'
})
export class ParametresFiscaux implements OnInit {

  // ============================================================
  // DÉPENDANCES
  // ============================================================

  private readonly fb = inject(FormBuilder);

  private readonly parametresFiscauxService =
    inject(ParametresFiscauxService);

  private readonly regimesFiscauxService =
    inject(RegimesFiscauxService);

  private readonly messageService =
    inject(MessageService);

  private readonly confirmationService =
    inject(ConfirmationService);

  // ============================================================
  // DONNÉES
  // ============================================================

  parametresFiscaux: ParametreFiscalDto[] = [];

  regimesFiscaux: RegimeFiscalDto[] = [];

  loading = false;
  saving = false;
  loadingRegimes = false;

  recherche = '';

  filtreAnnee: number | null = null;
  filtreType: number | null = null;

  anneesOptions: DropdownItem[] = [];

  // ============================================================
  // PERMISSIONS
  // ============================================================

  canAccessParametresFiscaux = false;
  canManageParametresFiscaux = false;

  // ============================================================
  // OPTIONS DES LISTES DÉROULANTES
  // ============================================================

  /**
   * Énumération C# TypeParametreFiscal.
   *
   * Taux = 1
   * MontantFixe = 2
   * PourcentageForfaitaire = 3
   * Seuil = 4
   */
  typeOptions: TypeParametreOption[] = [
    { label: 'Taux', value: 1 },
    { label: 'Montant fixe', value: 2 },
    { label: 'Pourcentage forfaitaire', value: 3 },
    { label: 'Seuil', value: 4 }
  ];

  /**
   * Énumération C# TypeImpotFiscal.
   */
  typeImpotOptions: DropdownItem[] = [
    { label: 'Non défini', value: 0 },
    { label: 'Propriété foncière', value: 1 },
    { label: 'Revenus fonciers', value: 2 },
    { label: 'Précompte sur loyers', value: 3 },
    { label: 'IRPP', value: 4 },
    { label: 'Impôt sur les sociétés', value: 5 },
    { label: 'Plus-value immobilière', value: 6 },
    { label: 'Droits d’enregistrement', value: 7 },
    { label: 'TVA', value: 8 },
    { label: 'Autre', value: 99 }
  ];

  /**
   * Régimes fiscaux actifs récupérés depuis le backend.
   *
   * value correspond à RegimeFiscal.Id.
   */
  regimeFiscalOptions: DropdownItem[] = [];

  // ============================================================
  // DIALOGUE ET FORMULAIRE
  // ============================================================

  parametreFiscalDialog = false;

  parametreFiscalForm!: FormGroup;

  isEditMode = false;

  selectedParametreFiscalId?: string;

  // ============================================================
  // INITIALISATION
  // ============================================================

  ngOnInit(): void {
    this.verifierPermissions();

    this.initForm();

    if (this.canAccessParametresFiscaux) {
      this.chargerParametresFiscaux();
      this.chargerRegimesFiscaux();
    }
  }

  // ============================================================
  // PERMISSIONS
  // ============================================================

  private verifierPermissions(): void {

    this.canAccessParametresFiscaux =
      this.parametresFiscauxService
        .canAccessParametresFiscaux();

    this.canManageParametresFiscaux =
      this.parametresFiscauxService
        .canManageParametresFiscaux();
  }

  // ============================================================
  // FORMULAIRE
  // ============================================================

  private initForm(): void {

    this.parametreFiscalForm = this.fb.group({

      anneeFiscale: [
        new Date().getFullYear(),
        [
          Validators.required,
          Validators.min(2000),
          Validators.max(2100)
        ]
      ],

      codeRegle: [
        '',
        [
          Validators.required,
          Validators.maxLength(100)
        ]
      ],

      typeImpot: [
        0,
        Validators.required
      ],

      regimeFiscalId: [
        null
      ],

      description: [
        '',
        [
          Validators.required,
          Validators.maxLength(1000)
        ]
      ],

      valeur: [
        0,
        [
          Validators.required,
          Validators.min(0)
        ]
      ],

      typeParametre: [
        null,
        Validators.required
      ],

      dateDebutValidite: [
        new Date(),
        Validators.required
      ],

      dateFinValidite: [
        null
      ],

      referenceLegale: [
        '',
        Validators.maxLength(1000)
      ],

      dateDerniereVerification: [
        null
      ],

      conditionsApplication: [
        '',
        Validators.maxLength(2000)
      ]

    });
  }

  // ============================================================
  // CHARGEMENT DES PARAMÈTRES FISCAUX
  // ============================================================

  chargerParametresFiscaux(): void {

    this.loading = true;

    this.parametresFiscauxService
      .getParametresFiscaux()
      .subscribe({

        next: (data: ParametreFiscalDto[]) => {

          this.parametresFiscaux =
            Array.isArray(data) ? [...data] : [];

          this.construireAnneesOptions();

          this.loading = false;
        },

        error: (err: HttpErrorResponse) => {

          this.loading = false;

          this.traiterErreurHttp(err, 'chargement');
        }

      });
  }

  // ============================================================
  // CHARGEMENT DES RÉGIMES FISCAUX
  // ============================================================

  chargerRegimesFiscaux(): void {

    this.loadingRegimes = true;

    this.regimesFiscauxService
      .getRegimesFiscaux(true)
      .subscribe({

        next: (data: RegimeFiscalDto[]) => {

          this.regimesFiscaux =
            Array.isArray(data) ? [...data] : [];

          this.regimeFiscalOptions =
            this.regimesFiscaux.map(regime => ({
              label: `${regime.code} - ${regime.libelle}`,
              value: regime.id
            }));

          this.loadingRegimes = false;
        },

        error: (err: HttpErrorResponse) => {

          this.loadingRegimes = false;

          console.error(
            'Erreur lors du chargement des régimes fiscaux :',
            err
          );

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de charger les régimes fiscaux actifs.'
          });
        }

      });
  }

  // ============================================================
  // ANNÉES FISCALES
  // ============================================================

  private construireAnneesOptions(): void {

    const annees = new Set<number>();

    annees.add(new Date().getFullYear());

    for (const parametre of this.parametresFiscaux) {
      annees.add(parametre.anneeFiscale);
    }

    this.anneesOptions = [...annees]
      .sort((a, b) => b - a)
      .map(annee => ({
        label: String(annee),
        value: annee
      }));
  }

  // ============================================================
  // RECHERCHE ET FILTRES
  // ============================================================

  get parametresFiltres(): ParametreFiscalDto[] {

    const terme = this.recherche.trim().toLowerCase();

    return this.parametresFiscaux.filter(parametre => {

      const correspondRecherche =
        !terme ||
        parametre.codeRegle?.toLowerCase().includes(terme) ||
        parametre.description?.toLowerCase().includes(terme) ||
        parametre.referenceLegale?.toLowerCase().includes(terme) ||
        this.getTypeImpotLabel(parametre.typeImpot)
          .toLowerCase()
          .includes(terme);

      const correspondAnnee =
        this.filtreAnnee === null ||
        parametre.anneeFiscale === this.filtreAnnee;

      const correspondType =
        this.filtreType === null ||
        parametre.typeParametre === this.filtreType;

      return correspondRecherche &&
        correspondAnnee &&
        correspondType;

    });
  }

  reinitialiserFiltres(): void {

    this.recherche = '';
    this.filtreAnnee = null;
    this.filtreType = null;
  }

  // ============================================================
  // AFFICHAGE DES TYPES DE PARAMÈTRES
  // ============================================================

  getTypeLabel(type: number): string {

    return this.typeOptions.find(
      option => option.value === type
    )?.label ?? 'Type inconnu';
  }

  getTypeSeverity(
    type: number
  ): 'info' | 'success' | 'warn' | 'secondary' {

    switch (type) {

      case 1:
        return 'success';

      case 2:
        return 'warn';

      case 3:
        return 'info';

      case 4:
        return 'secondary';

      default:
        return 'secondary';
    }
  }

  // ============================================================
  // AFFICHAGE DES TYPES D'IMPÔTS
  // ============================================================

  getTypeImpotLabel(type: number): string {

    return this.typeImpotOptions.find(
      option => option.value === type
    )?.label ?? 'Type d’impôt inconnu';
  }

  // ============================================================
  // FORMATAGE DES VALEURS
  // ============================================================

  formaterValeur(parametre: ParametreFiscalDto): string {

    if (
      parametre.typeParametre === 1 ||
      parametre.typeParametre === 3
    ) {

      return `${(parametre.valeur * 100).toLocaleString('fr-FR', {
        maximumFractionDigits: 4
      })} %`;
    }

    return parametre.valeur.toLocaleString('fr-FR', {
      maximumFractionDigits: 4
    });
  }

  // ============================================================
  // RÉINITIALISATION DU FORMULAIRE
  // ============================================================

  private valeursInitialesFormulaire(): Record<string, unknown> {

    return {

      anneeFiscale: new Date().getFullYear(),

      codeRegle: '',

      typeImpot: 0,

      regimeFiscalId: null,

      description: '',

      valeur: 0,

      typeParametre: null,

      dateDebutValidite: new Date(),

      dateFinValidite: null,

      referenceLegale: '',

      dateDerniereVerification: null,

      conditionsApplication: ''

    };
  }

  // ============================================================
  // CRÉATION
  // ============================================================

  openNew(): void {

    if (!this.canManageParametresFiscaux) {
      this.afficherAccesRefuse();
      return;
    }

    this.isEditMode = false;

    this.selectedParametreFiscalId = undefined;

    this.parametreFiscalForm.reset(
      this.valeursInitialesFormulaire()
    );

    this.parametreFiscalDialog = true;
  }

  // ============================================================
  // MODIFICATION
  // ============================================================

  editParametreFiscal(
    parametre: ParametreFiscalDto
  ): void {

    if (!this.canManageParametresFiscaux) {
      this.afficherAccesRefuse();
      return;
    }

    if (!parametre.id) {

      this.messageService.add({
        severity: 'error',
        summary: 'Erreur',
        detail:
          'L’identifiant du paramètre fiscal est introuvable.'
      });

      return;
    }

    this.isEditMode = true;

    this.selectedParametreFiscalId = parametre.id;

    this.parametreFiscalForm.reset({

      anneeFiscale: parametre.anneeFiscale,

      codeRegle: parametre.codeRegle ?? '',

      typeImpot: parametre.typeImpot ?? 0,

      regimeFiscalId: parametre.regimeFiscalId ?? null,

      description: parametre.description ?? '',

      valeur: parametre.valeur,

      typeParametre: parametre.typeParametre,

      dateDebutValidite:
        this.convertirDate(parametre.dateDebutValidite),

      dateFinValidite:
        parametre.dateFinValidite
          ? this.convertirDate(parametre.dateFinValidite)
          : null,

      referenceLegale: parametre.referenceLegale ?? '',

      dateDerniereVerification:
        parametre.dateDerniereVerification
          ? this.convertirDate(parametre.dateDerniereVerification)
          : null,

      conditionsApplication:
        parametre.conditionsApplication ?? ''

    });

    this.parametreFiscalDialog = true;
  }

  // ============================================================
  // SAUVEGARDE
  // ============================================================

  saveParametreFiscal(): void {

    if (!this.canManageParametresFiscaux) {
      this.afficherAccesRefuse();
      return;
    }

    if (this.saving) {
      return;
    }

    if (this.parametreFiscalForm.invalid) {

      this.parametreFiscalForm.markAllAsTouched();

      return;
    }

    const value = this.parametreFiscalForm.getRawValue();

    const dateDebut = this.convertirDate(
      value.dateDebutValidite
    );

    const dateFin = value.dateFinValidite
      ? this.convertirDate(value.dateFinValidite)
      : null;

    const dateVerification =
      value.dateDerniereVerification
        ? this.convertirDate(value.dateDerniereVerification)
        : null;

    if (
      !dateDebut ||
      (dateFin && dateFin.getTime() < dateDebut.getTime())
    ) {

      this.messageService.add({
        severity: 'error',
        summary: 'Dates invalides',
        detail:
          'La date de fin doit être supérieure ou égale à la date de début.'
      });

      return;
    }

    const payload: CreerParametreFiscalRequest = {

      anneeFiscale: Number(value.anneeFiscale),

      codeRegle: String(value.codeRegle ?? '')
        .trim()
        .toUpperCase(),

      typeImpot: Number(value.typeImpot),

      regimeFiscalId: value.regimeFiscalId || null,

      description: String(value.description ?? '').trim(),

      valeur: Number(value.valeur),

      typeParametre: Number(value.typeParametre),

      dateDebutValidite:
        this.formaterDatePourApi(dateDebut),

      dateFinValidite: dateFin
        ? this.formaterDatePourApi(dateFin)
        : null,

      referenceLegale:
        String(value.referenceLegale ?? '').trim() || null,

      dateDerniereVerification: dateVerification
        ? this.formaterDatePourApi(dateVerification)
        : null,

      conditionsApplication:
        String(value.conditionsApplication ?? '').trim() || null

    };

    if (
      !payload.codeRegle ||
      !payload.description
    ) {

      this.parametreFiscalForm.markAllAsTouched();

      return;
    }

    this.saving = true;

    // --------------------------------------------------------
    // MODIFICATION
    // --------------------------------------------------------

    if (this.isEditMode) {

      if (!this.selectedParametreFiscalId) {

        this.saving = false;

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'L’identifiant du paramètre fiscal est manquant.'
        });

        return;
      }

      const request: ModifierParametreFiscalRequest = payload;

      this.parametresFiscauxService
        .updateParametreFiscal(
          this.selectedParametreFiscalId,
          request
        )
        .subscribe({

          next: () => {

            this.saving = false;

            this.messageService.add({
              severity: 'success',
              summary: 'Succès',
              detail:
                'Paramètre fiscal modifié avec succès.'
            });

            this.fermerDialog();

            this.chargerParametresFiscaux();
          },

          error: (err: HttpErrorResponse) => {

            this.saving = false;

            this.traiterErreurHttp(err, 'modification');
          }

        });

      return;
    }

    // --------------------------------------------------------
    // CRÉATION
    // --------------------------------------------------------

    this.parametresFiscauxService
      .createParametreFiscal(payload)
      .subscribe({

        next: () => {

          this.saving = false;

          this.messageService.add({
            severity: 'success',
            summary: 'Succès',
            detail:
              'Paramètre fiscal créé avec succès.'
          });

          this.fermerDialog();

          this.chargerParametresFiscaux();
        },

        error: (err: HttpErrorResponse) => {

          this.saving = false;

          this.traiterErreurHttp(err, 'création');
        }

      });
  }

  // ============================================================
  // FERMETURE DU DIALOGUE
  // ============================================================

  fermerDialog(): void {

    this.parametreFiscalDialog = false;

    this.isEditMode = false;

    this.selectedParametreFiscalId = undefined;

    this.parametreFiscalForm.reset(
      this.valeursInitialesFormulaire()
    );
  }

  // ============================================================
  // SUPPRESSION LOGIQUE
  // ============================================================

  deleteParametreFiscal(
    parametre: ParametreFiscalDto
  ): void {

    if (!this.canManageParametresFiscaux) {
      this.afficherAccesRefuse();
      return;
    }

    if (!parametre.id) {
      return;
    }

    const id = parametre.id;

    this.confirmationService.confirm({

      message:
        `Voulez-vous vraiment supprimer le paramètre « ${parametre.codeRegle} » ?`,

      header: 'Confirmation de suppression',

      icon: 'pi pi-exclamation-triangle',

      acceptLabel: 'Oui, supprimer',

      rejectLabel: 'Annuler',

      acceptButtonStyleClass: 'p-button-danger',

      accept: () => {

        this.parametresFiscauxService
          .deleteParametreFiscal(id)
          .subscribe({

            next: () => {

              this.messageService.add({
                severity: 'success',
                summary: 'Succès',
                detail:
                  'Paramètre fiscal supprimé avec succès.'
              });

              this.chargerParametresFiscaux();
            },

            error: (err: HttpErrorResponse) => {

              this.traiterErreurHttp(err, 'suppression');
            }

          });
      }

    });
  }

  // ============================================================
  // UTILITAIRES DE DATE
  // ============================================================

  /**
   * Convertit une date reçue du backend ou du formulaire
   * en date locale, sans décalage du jour affiché.
   */
  private convertirDate(
    value: string | Date | null | undefined
  ): Date | null {

    if (!value) {
      return null;
    }

    if (value instanceof Date) {

      if (Number.isNaN(value.getTime())) {
        return null;
      }

      return new Date(
        value.getFullYear(),
        value.getMonth(),
        value.getDate()
      );
    }

    const correspondance =
      /^(\d{4})-(\d{2})-(\d{2})/.exec(value);

    if (correspondance) {

      const annee = Number(correspondance[1]);
      const mois = Number(correspondance[2]);
      const jour = Number(correspondance[3]);

      const date = new Date(annee, mois - 1, jour);

      if (
        date.getFullYear() !== annee ||
        date.getMonth() !== mois - 1 ||
        date.getDate() !== jour
      ) {
        return null;
      }

      return date;
    }

    const date = new Date(value);

    return Number.isNaN(date.getTime())
      ? null
      : new Date(
          date.getFullYear(),
          date.getMonth(),
          date.getDate()
        );
  }

  /**
   * Transmet une date sans fuseau horaire.
   *
   * Cela évite qu'une date sélectionnée à minuit
   * soit convertie en jour précédent par toISOString()
   * dans les fuseaux horaires négatifs.
   */
  private formaterDatePourApi(date: Date): string {

    const annee = date.getFullYear();

    const mois = String(date.getMonth() + 1)
      .padStart(2, '0');

    const jour = String(date.getDate())
      .padStart(2, '0');

    return `${annee}-${mois}-${jour}T00:00:00`;
  }

  // ============================================================
  // IDENTIFIANTS
  // ============================================================

  getShortId(id?: string): string {

    return id
      ? id.substring(0, 8).toUpperCase()
      : 'N/A';
  }

  // ============================================================
  // ACCÈS REFUSÉ
  // ============================================================

  private afficherAccesRefuse(): void {

    this.messageService.add({
      severity: 'warn',
      summary: 'Accès refusé',
      detail:
        'Vous ne disposez pas des droits nécessaires pour effectuer cette opération.'
    });
  }

  // ============================================================
  // GESTION DES ERREURS HTTP
  // ============================================================

  private traiterErreurHttp(
    err: HttpErrorResponse,
    action:
      | 'chargement'
      | 'création'
      | 'modification'
      | 'suppression'
  ): void {

    console.error(
      `Erreur lors du ${action} du paramètre fiscal :`,
      err
    );

    if (err.status === 401) {

      this.messageService.add({
        severity: 'error',
        summary: 'Non authentifié',
        detail:
          'Votre session a expiré. Veuillez vous reconnecter.'
      });

      return;
    }

    if (err.status === 403) {

      this.messageService.add({
        severity: 'warn',
        summary: 'Accès refusé',
        detail:
          'Vous ne disposez pas des droits nécessaires.'
      });

      return;
    }

    const apiMessage =
      err.error?.message ??
      err.error?.title;

    if (
      typeof apiMessage === 'string' &&
      apiMessage.trim()
    ) {

      this.messageService.add({
        severity: 'error',
        summary: 'Erreur',
        detail: apiMessage,
        life: 5000
      });

      return;
    }

    this.messageService.add({
      severity: 'error',
      summary: 'Erreur',
      detail:
        `Une erreur est survenue lors du ${action} du paramètre fiscal (code ${err.status || 'inconnu'}).`,
      life: 5000
    });
  }
}
