
import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';

import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { FormsModule } from '@angular/forms';

import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';

import {
  OptionDeductionFiscaleDto,
  CreerOptionDeductionFiscaleRequest,
  ModifierOptionDeductionFiscaleRequest,
  ModeDeductionCharges,
  MODES_DEDUCTION_OPTIONS
} from '../models/gestimmo.models';

import { OptionsDeductionFiscalesService } from '../services/options-deduction-fiscales.service';

@Component({
  selector: 'app-options-deduction-fiscales',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    ButtonModule,
    ConfirmDialogModule,
    DatePickerModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TableModule,
    TagModule,
    TextareaModule,
    ToastModule,
    TooltipModule
  ],
  templateUrl: './optionsdeductionfiscales.html',
  styleUrl: './optionsdeductionfiscales.scss'
})
export class OptionsDeductionFiscales implements OnInit {

  private readonly fb = inject(FormBuilder);
  private readonly service = inject(OptionsDeductionFiscalesService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  // ============================================================
  // DONNÉES
  // ============================================================

  options: OptionDeductionFiscaleDto[] = [];

  readonly modesDeduction = MODES_DEDUCTION_OPTIONS;

  anneeFiltre = new Date().getFullYear();

  chargement = false;
  enregistrement = false;

  // ============================================================
  // FORMULAIRE
  // ============================================================

  formulaireVisible = false;
  modeModification = false;

  optionSelectionnee: OptionDeductionFiscaleDto | null = null;

  formulaire: FormGroup = this.fb.group({
    anneeFiscale: [
      new Date().getFullYear(),
      [
        Validators.required,
        Validators.min(2000),
        Validators.max(2100)
      ]
    ],

    modeDeduction: [
      ModeDeductionCharges.Forfait30Pourcent,
      Validators.required
    ],

    dateConfirmation: [null],

    observations: [
      '',
      Validators.maxLength(1000)
    ]
  });

  // ============================================================
  // ÉTAT DU VERROUILLAGE
  // ============================================================

  get estOptionVerrouillee(): boolean {
    return this.optionSelectionnee?.estVerrouillee ?? false;
  }

  get dateVerrouillageFormulaire(): Date | null {
    return this.optionSelectionnee
      ? this.convertirEnDateLocale(
          this.optionSelectionnee.dateVerrouillage
        )
      : null;
  }

  // ============================================================
  // INITIALISATION
  // ============================================================

  ngOnInit(): void {
    this.chargerOptions();
  }

  // ============================================================
  // CHARGEMENT DES OPTIONS
  // ============================================================

  chargerOptions(): void {
    this.chargement = true;

    this.service.getAll(this.anneeFiltre || undefined).subscribe({
      next: (resultat) => {
        this.options = resultat ?? [];
        this.chargement = false;
      },

      error: (erreur: HttpErrorResponse) => {
        this.chargement = false;
        this.afficherErreur(erreur);
      }
    });
  }

  rechercher(): void {
    this.chargerOptions();
  }

  reinitialiserFiltre(): void {
    this.anneeFiltre = new Date().getFullYear();
    this.chargerOptions();
  }

  // ============================================================
  // CRÉATION
  // ============================================================

  ouvrirCreation(): void {
    this.modeModification = false;
    this.optionSelectionnee = null;

    this.formulaire.reset({
      anneeFiscale: this.anneeFiltre || new Date().getFullYear(),
      modeDeduction: ModeDeductionCharges.Forfait30Pourcent,
      dateConfirmation: null,
      observations: ''
    });

    this.formulaire.enable();

    this.formulaireVisible = true;
  }

  // ============================================================
  // MODIFICATION
  // ============================================================

  ouvrirModification(option: OptionDeductionFiscaleDto): void {

    if (option.estVerrouillee) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Modification impossible',
        detail: 'Cette option fiscale est verrouillée.'
      });

      return;
    }

    this.modeModification = true;
    this.optionSelectionnee = option;

    this.formulaire.reset({
      anneeFiscale: option.anneeFiscale,
      modeDeduction: option.modeDeduction,
      dateConfirmation: this.convertirEnDateLocale(
        option.dateConfirmation
      ),
      observations: option.observations ?? ''
    });

    this.formulaire.enable();

    this.formulaireVisible = true;
  }

  // ============================================================
  // ENREGISTREMENT
  // ============================================================

  enregistrer(): void {

    if (this.formulaire.invalid) {
      this.formulaire.markAllAsTouched();
      return;
    }

    if (this.estOptionVerrouillee) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Option verrouillée',
        detail: 'Cette option ne peut plus être modifiée.'
      });

      return;
    }

    const valeur = this.formulaire.getRawValue();

    const dateConfirmation = valeur.dateConfirmation
      ? this.formaterDatePourApi(valeur.dateConfirmation)
      : null;

    const request: CreerOptionDeductionFiscaleRequest = {
      anneeFiscale: Number(valeur.anneeFiscale),

      modeDeduction: Number(
        valeur.modeDeduction
      ) as ModeDeductionCharges,

      dateConfirmation,

      observations: valeur.observations?.trim() || null
    };

    this.enregistrement = true;

    if (this.modeModification && this.optionSelectionnee) {

      const modification: ModifierOptionDeductionFiscaleRequest = {
        anneeFiscale: request.anneeFiscale,
        modeDeduction: request.modeDeduction,
        dateConfirmation: request.dateConfirmation,
        observations: request.observations
      };

      this.modifierOption(
        this.optionSelectionnee.id,
        modification
      );

    } else {

      this.creerOption(request);

    }
  }

  // ============================================================
  // CRÉATION API
  // ============================================================

  private creerOption(
    request: CreerOptionDeductionFiscaleRequest
  ): void {

    this.service.create(request).subscribe({

      next: () => {
        this.enregistrement = false;
        this.formulaireVisible = false;

        this.messageService.add({
          severity: 'success',
          summary: 'Création réussie',
          detail: 'L’option de déduction fiscale a été créée.'
        });

        this.chargerOptions();
      },

      error: (erreur: HttpErrorResponse) => {
        this.enregistrement = false;
        this.afficherErreur(erreur);
      }

    });
  }

  // ============================================================
  // MODIFICATION API
  // ============================================================

  private modifierOption(
    id: string,
    request: ModifierOptionDeductionFiscaleRequest
  ): void {

    this.service.update(id, request).subscribe({

      next: () => {
        this.enregistrement = false;
        this.formulaireVisible = false;
        this.optionSelectionnee = null;

        this.messageService.add({
          severity: 'success',
          summary: 'Modification réussie',
          detail: 'L’option de déduction fiscale a été modifiée.'
        });

        this.chargerOptions();
      },

      error: (erreur: HttpErrorResponse) => {
        this.enregistrement = false;
        this.afficherErreur(erreur);
      }

    });
  }

  // ============================================================
  // ANNULATION
  // ============================================================

  annulerFormulaire(): void {
    this.formulaireVisible = false;
    this.optionSelectionnee = null;
    this.formulaire.reset();
    this.formulaire.enable();
  }

  // ============================================================
  // VERROUILLAGE
  // ============================================================

  confirmerVerrouillage(
    option: OptionDeductionFiscaleDto
  ): void {

    if (option.estVerrouillee) {
      return;
    }

    if (!option.dateConfirmation) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Confirmation nécessaire',
        detail:
          'Vous devez confirmer le choix de déduction avant de verrouiller cette option.'
      });

      return;
    }

    this.confirmationService.confirm({

      header: 'Verrouiller l’option fiscale',

      message:
        `Voulez-vous verrouiller l'option de déduction fiscale pour ${option.anneeFiscale} ? Cette opération empêchera sa modification.`,

      icon: 'pi pi-lock',

      acceptLabel: 'Verrouiller',
      rejectLabel: 'Annuler',

      accept: () => this.verrouillerOption(option)

    });
  }

  private verrouillerOption(
    option: OptionDeductionFiscaleDto
  ): void {

    this.service.verrouiller(option.id).subscribe({

      next: () => {

        this.messageService.add({
          severity: 'success',
          summary: 'Verrouillage réussi',
          detail: 'L’option fiscale a été verrouillée.'
        });

        this.chargerOptions();

      },

      error: (erreur: HttpErrorResponse) => {
        this.afficherErreur(erreur);
      }

    });
  }

  // ============================================================
  // SUPPRESSION
  // ============================================================

  confirmerSuppression(
    option: OptionDeductionFiscaleDto
  ): void {

    if (option.estVerrouillee) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Suppression impossible',
        detail: 'Une option verrouillée ne peut pas être supprimée.'
      });

      return;
    }

    this.confirmationService.confirm({

      header: 'Supprimer l’option fiscale',

      message:
        `Voulez-vous vraiment supprimer l'option de déduction fiscale de ${option.anneeFiscale} ?`,

      icon: 'pi pi-exclamation-triangle',

      acceptLabel: 'Supprimer',
      rejectLabel: 'Annuler',

      acceptButtonStyleClass: 'p-button-danger',

      accept: () => this.supprimerOption(option)

    });
  }

  private supprimerOption(
    option: OptionDeductionFiscaleDto
  ): void {

    this.service.delete(option.id).subscribe({

      next: () => {

        this.messageService.add({
          severity: 'success',
          summary: 'Suppression réussie',
          detail: 'L’option de déduction fiscale a été supprimée.'
        });

        this.chargerOptions();

      },

      error: (erreur: HttpErrorResponse) => {
        this.afficherErreur(erreur);
      }

    });
  }

  // ============================================================
  // PRÉSENTATION
  // ============================================================

  libelleModeDeduction(
    mode: ModeDeductionCharges
  ): string {

    switch (mode) {

      case ModeDeductionCharges.Forfait30Pourcent:
        return 'Forfait de 30 %';

      case ModeDeductionCharges.FraisReels:
        return 'Frais réels';

      default:
        return 'Non défini';

    }
  }

  estVerrouillee(
    option: OptionDeductionFiscaleDto
  ): boolean {
    return option.estVerrouillee;
  }

  get nombreOptions(): number {
    return this.options.length;
  }

  get nombreOptionsVerrouillees(): number {
    return this.options.filter(
      x => x.estVerrouillee
    ).length;
  }

  get nombreOptionsModifiables(): number {
    return this.options.filter(
      x => !x.estVerrouillee
    ).length;
  }

  // ============================================================
  // GESTION DES DATES
  // ============================================================

  /**
   * Convertit une date reçue de l'API en Date locale.
   * Évite le décalage de jour lié aux conversions UTC.
   */
  private convertirEnDateLocale(
    valeur: string | Date | null | undefined
  ): Date | null {

    if (!valeur) {
      return null;
    }

    if (valeur instanceof Date) {
      return new Date(
        valeur.getFullYear(),
        valeur.getMonth(),
        valeur.getDate()
      );
    }

    const partieDate = valeur.substring(0, 10);
    const parties = partieDate.split('-');

    if (parties.length !== 3) {
      return null;
    }

    const annee = Number(parties[0]);
    const mois = Number(parties[1]);
    const jour = Number(parties[2]);

    if (!annee || !mois || !jour) {
      return null;
    }

    return new Date(annee, mois - 1, jour);
  }

  /**
   * Sérialise une date au format ISO sans décalage UTC.
   */
  private formaterDatePourApi(date: Date | string): string {

    const valeur = date instanceof Date
      ? date
      : new Date(date);

    const annee = valeur.getFullYear();
    const mois = String(valeur.getMonth() + 1).padStart(2, '0');
    const jour = String(valeur.getDate()).padStart(2, '0');

    return `${annee}-${mois}-${jour}T00:00:00`;
  }

  // ============================================================
  // GESTION DES ERREURS
  // ============================================================

  private afficherErreur(
    erreur: HttpErrorResponse
  ): void {

    const message =
      erreur.error?.message ||
      erreur.error?.title ||
      erreur.error?.detail ||
      erreur.message ||
      'Une erreur est survenue lors de l’opération.';

    this.messageService.add({

      severity: 'error',
      summary: 'Erreur',
      detail: message,
      life: 6000

    });
  }

}
