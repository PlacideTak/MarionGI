import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { MessageService, ConfirmationService } from 'primeng/api';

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

import { DeclarationsFiscalesService } from '../services/declarations-fiscales.service';
import { ReglementFiscalService } from '../services/reglement-fiscal.service';

import {
  DeclarationFiscaleDto,
  TypeImpotFiscal
} from '../models/gestimmo.models';

import {
  ReglementFiscalDto,
  CreerReglementFiscalRequest,
  TypeReglementFiscal,
  StatutReglementFiscal,
  ModePaiement
} from '../models/reglement-fiscal.model';

@Component({
  selector: 'app-reglementsfiscaux',
  standalone: true,
  templateUrl: './reglementsfiscaux.html',
  styleUrls: ['./reglementsfiscaux.scss'],
  imports: [
    CommonModule,
    FormsModule,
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
  ]
})
export class ReglementsFiscaux implements OnInit {

  private readonly declarationsService = inject(DeclarationsFiscalesService);
  private readonly reglementsService = inject(ReglementFiscalService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  // ============================================================
  // DONNÉES
  // ============================================================

  declarations: DeclarationFiscaleDto[] = [];
  reglements: ReglementFiscalDto[] = [];

  isLoading = false;
  isSaving = false;

  // ============================================================
  // FILTRES
  // ============================================================

  filtreAnnee: number | null = null;
  filtreTypeImpot: TypeImpotFiscal | null = null;
  filtreStatut: StatutReglementFiscal | null = null;

  anneesDisponibles: { label: string; value: number }[] = [];

  typeImpotOptions = [
    { label: 'Propriété foncière', value: TypeImpotFiscal.ProprieteFonciere },
    { label: 'Revenus fonciers', value: TypeImpotFiscal.RevenusFonciers },
    { label: 'Précompte sur loyers', value: TypeImpotFiscal.PrecompteSurLoyers },
    { label: 'IRPP', value: TypeImpotFiscal.IRPP },
    { label: 'Impôt sur les sociétés', value: TypeImpotFiscal.ImpotSocietes },
    { label: 'Plus-value immobilière', value: TypeImpotFiscal.PlusValueImmobiliere },
    { label: 'Droits d’enregistrement', value: TypeImpotFiscal.DroitsEnregistrement },
    { label: 'TVA', value: TypeImpotFiscal.TVA },
    { label: 'Autre', value: TypeImpotFiscal.Autre }
  ];

  statutOptions = [
    { label: 'En attente', value: StatutReglementFiscal.EnAttente },
    { label: 'Confirmé', value: StatutReglementFiscal.Confirme },
    { label: 'Rejeté', value: StatutReglementFiscal.Rejete },
    { label: 'Annulé', value: StatutReglementFiscal.Annule }
  ];

  // ============================================================
  // FORMULAIRE
  // ============================================================

  afficherDialog = false;
  afficherDialogRejet = false;

  declarationFiscaleId: string | null = null;
  typeReglement = TypeReglementFiscal.PaiementPartiel;
  montant: number | null = null;
  datePaiement: Date = new Date();
  modePaiement = ModePaiement.Especes;
  referencePaiement = '';
  referenceQuittance = '';
  observations = '';

  reglementSelectionne: ReglementFiscalDto | null = null;
  motifRejet = '';

  soldeRestant: number | null = null;
  isLoadingSolde = false;

  declarationOptions: { label: string; value: string }[] = [];

  typeReglementOptions = [
    { label: 'Acompte', value: TypeReglementFiscal.Acompte },
    { label: 'Paiement partiel', value: TypeReglementFiscal.PaiementPartiel },
    { label: 'Solde', value: TypeReglementFiscal.Solde },
    { label: 'Régularisation', value: TypeReglementFiscal.Regularisation }
  ];

  modePaiementOptions = [
    { label: 'Orange Money', value: ModePaiement.OrangeMoney },
    { label: 'MTN Money', value: ModePaiement.MtnMoney },
    { label: 'Espèces', value: ModePaiement.Especes },
    { label: 'M2U', value: ModePaiement.M2u },
    { label: 'Sara Money', value: ModePaiement.SaraMoney },
    { label: 'NotchPay', value: ModePaiement.Notchpay }
  ];

  // ============================================================
  // INITIALISATION
  // ============================================================

  ngOnInit(): void {
    this.chargerDonnees();
  }

  chargerDonnees(): void {
    this.isLoading = true;

    this.declarationsService.getAll().subscribe({
      next: declarations => {
        this.declarations = declarations;

        this.declarationOptions = declarations.map(d => ({
          label: `${d.anneeFiscale} - ${this.getTypeImpotLabel(d.typeImpot)}`,
          value: d.id
        }));

        this.anneesDisponibles = [
          ...new Set(declarations.map(d => d.anneeFiscale))
        ]
          .sort((a, b) => b - a)
          .map(annee => ({
            label: annee.toString(),
            value: annee
          }));

        this.chargerReglements();
      },
      error: erreur => {
        this.isLoading = false;
        this.afficherErreur(erreur, 'Impossible de charger les déclarations fiscales.');
      }
    });
  }

  chargerReglements(): void {
    this.reglementsService.getBySociete().subscribe({
      next: resultats => {
        this.reglements = resultats;
        this.isLoading = false;
      },
      error: erreur => {
        this.isLoading = false;
        this.afficherErreur(erreur, 'Impossible de charger les règlements fiscaux.');
      }
    });
  }

  // ============================================================
  // FILTRAGE
  // ============================================================

  get reglementsFiltres(): ReglementFiscalDto[] {
    return this.reglements.filter(r => {
      const declaration = this.declarations.find(
        d => d.id === r.declarationFiscaleId
      );

      if (!declaration) {
        return false;
      }

      if (
        this.filtreAnnee !== null &&
        declaration.anneeFiscale !== this.filtreAnnee
      ) {
        return false;
      }

      if (
        this.filtreTypeImpot !== null &&
        declaration.typeImpot !== this.filtreTypeImpot
      ) {
        return false;
      }

      if (
        this.filtreStatut !== null &&
        r.statut !== this.filtreStatut
      ) {
        return false;
      }

      return true;
    });
  }

  reinitialiserFiltres(): void {
    this.filtreAnnee = null;
    this.filtreTypeImpot = null;
    this.filtreStatut = null;
  }

  // ============================================================
  // NOUVEAU RÈGLEMENT
  // ============================================================

  ouvrirNouveauReglement(): void {
    this.reinitialiserFormulaire();
    this.afficherDialog = true;
  }

  reinitialiserFormulaire(): void {
    this.declarationFiscaleId = null;
    this.typeReglement = TypeReglementFiscal.PaiementPartiel;
    this.montant = null;
    this.datePaiement = new Date();
    this.modePaiement = ModePaiement.Especes;
    this.referencePaiement = '';
    this.referenceQuittance = '';
    this.observations = '';
    this.soldeRestant = null;
  }

  onDeclarationChange(): void {
    this.soldeRestant = null;

    if (!this.declarationFiscaleId) {
      return;
    }

    this.isLoadingSolde = true;

    this.reglementsService
      .getSoldeRestant(this.declarationFiscaleId)
      .subscribe({
        next: resultat => {
          this.soldeRestant = resultat.soldeRestant;
          this.isLoadingSolde = false;
        },
        error: erreur => {
          this.isLoadingSolde = false;
          this.afficherErreur(erreur, 'Impossible de récupérer le solde restant.');
        }
      });
  }

  enregistrerReglement(): void {
    if (!this.declarationFiscaleId) {
      this.afficherAvertissement('Veuillez sélectionner une déclaration fiscale.');
      return;
    }

    if (!this.montant || this.montant <= 0) {
      this.afficherAvertissement('Le montant doit être supérieur à zéro.');
      return;
    }

    if (!this.datePaiement) {
      this.afficherAvertissement('Veuillez saisir une date de paiement.');
      return;
    }

    if (
      this.soldeRestant !== null &&
      this.montant > this.soldeRestant
    ) {
      this.afficherAvertissement(
        'Le montant dépasse le solde restant de la déclaration.'
      );
      return;
    }

    const request: CreerReglementFiscalRequest = {
      declarationFiscaleId: this.declarationFiscaleId,
      typeReglement: this.typeReglement,
      montant: this.montant,
      datePaiement: this.datePaiement.toISOString(),
      modePaiement: this.modePaiement,
      referencePaiement: this.referencePaiement.trim() || null,
      referenceQuittance: this.referenceQuittance.trim() || null,
      observations: this.observations.trim() || null
    };

    this.isSaving = true;

    this.reglementsService.enregistrer(request).subscribe({
      next: () => {
        this.isSaving = false;
        this.afficherDialog = false;

        this.messageService.add({
          severity: 'success',
          summary: 'Succès',
          detail: 'Le règlement fiscal a été enregistré.'
        });

        this.chargerReglements();
      },
      error: erreur => {
        this.isSaving = false;
        this.afficherErreur(erreur, 'Impossible d’enregistrer le règlement.');
      }
    });
  }

  // ============================================================
  // CONFIRMATION
  // ============================================================

  confirmerReglement(reglement: ReglementFiscalDto): void {
    this.confirmationService.confirm({
      header: 'Confirmer le règlement',
      message: `Confirmer le règlement de ${this.formaterMontant(reglement.montant)} ?`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Confirmer',
      rejectLabel: 'Annuler',
      accept: () => {
        this.reglementsService.confirmer(reglement.id).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: 'Succès',
              detail: 'Le règlement a été confirmé.'
            });

            this.chargerReglements();
          },
          error: erreur => {
            this.afficherErreur(erreur, 'Impossible de confirmer le règlement.');
          }
        });
      }
    });
  }

  // ============================================================
  // REJET
  // ============================================================

  ouvrirDialogRejet(reglement: ReglementFiscalDto): void {
    this.reglementSelectionne = reglement;
    this.motifRejet = '';
    this.afficherDialogRejet = true;
  }

  rejeterReglement(): void {
    if (!this.reglementSelectionne) {
      return;
    }

    if (!this.motifRejet.trim()) {
      this.afficherAvertissement('Veuillez préciser le motif du rejet.');
      return;
    }

    this.isSaving = true;

    this.reglementsService
      .rejeter(this.reglementSelectionne.id, this.motifRejet.trim())
      .subscribe({
        next: () => {
          this.isSaving = false;
          this.afficherDialogRejet = false;
          this.reglementSelectionne = null;

          this.messageService.add({
            severity: 'success',
            summary: 'Succès',
            detail: 'Le règlement a été rejeté.'
          });

          this.chargerReglements();
        },
        error: erreur => {
          this.isSaving = false;
          this.afficherErreur(erreur, 'Impossible de rejeter le règlement.');
        }
      });
  }

  // ============================================================
  // ANNULATION
  // ============================================================

  annulerReglement(reglement: ReglementFiscalDto): void {
    this.confirmationService.confirm({
      header: 'Annuler le règlement',
      message: 'Voulez-vous vraiment annuler ce règlement fiscal ?',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Oui, annuler',
      rejectLabel: 'Non',
      accept: () => {
        this.reglementsService.annuler(reglement.id).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: 'Succès',
              detail: 'Le règlement a été annulé.'
            });

            this.chargerReglements();
          },
          error: erreur => {
            this.afficherErreur(erreur, 'Impossible d’annuler le règlement.');
          }
        });
      }
    });
  }

  // ============================================================
  // LIBELLÉS
  // ============================================================

  getTypeImpotLabel(type: TypeImpotFiscal): string {
    return this.typeImpotOptions.find(o => o.value === type)?.label
      ?? 'Non défini';
  }

  getTypeReglementLabel(type: TypeReglementFiscal): string {
    return this.typeReglementOptions.find(o => o.value === type)?.label
      ?? 'Inconnu';
  }

  getStatutLabel(statut: StatutReglementFiscal): string {
    return this.statutOptions.find(o => o.value === statut)?.label
      ?? 'Inconnu';
  }

  getModePaiementLabel(mode: ModePaiement): string {
    return this.modePaiementOptions.find(o => o.value === mode)?.label
      ?? 'Inconnu';
  }

  getStatutSeverity(
    statut: StatutReglementFiscal
  ): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (statut) {
      case StatutReglementFiscal.Confirme:
        return 'success';

      case StatutReglementFiscal.EnAttente:
        return 'warn';

      case StatutReglementFiscal.Rejete:
        return 'danger';

      case StatutReglementFiscal.Annule:
        return 'secondary';

      default:
        return 'info';
    }
  }

  getDeclarationLabel(declarationId: string): string {
    const declaration = this.declarations.find(
      d => d.id === declarationId
    );

    if (!declaration) {
      return 'Déclaration introuvable';
    }

    return `${declaration.anneeFiscale} - ${this.getTypeImpotLabel(declaration.typeImpot)}`;
  }

  // ============================================================
  // INDICATEURS
  // ============================================================

  get totalConfirme(): number {
    return this.reglements
      .filter(r => r.statut === StatutReglementFiscal.Confirme)
      .reduce((total, r) => total + r.montant, 0);
  }

  get totalEnAttente(): number {
    return this.reglements
      .filter(r => r.statut === StatutReglementFiscal.EnAttente)
      .reduce((total, r) => total + r.montant, 0);
  }

  get nombreReglements(): number {
    return this.reglements.length;
  }

  // ============================================================
  // UTILITAIRES
  // ============================================================

  formaterMontant(montant: number | null | undefined): string {
    return `${(montant ?? 0).toLocaleString('fr-FR')} FCFA`;
  }

  formaterDate(date: string | null | undefined): string {
    if (!date) {
      return '-';
    }

    return new Date(date).toLocaleDateString('fr-FR');
  }

  private afficherAvertissement(detail: string): void {
    this.messageService.add({
      severity: 'warn',
      summary: 'Vérification',
      detail
    });
  }

  private afficherErreur(erreur: any, messageDefaut: string): void {
    const detail =
      erreur?.error?.message ||
      erreur?.error?.title ||
      messageDefaut;

    this.messageService.add({
      severity: 'error',
      summary: 'Erreur',
      detail
    });
  }
}
