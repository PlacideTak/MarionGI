import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { MessageService, ConfirmationService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SelectModule } from 'primeng/select';

import {
  DossierFiscalDto,
  DossierFiscalDetailDto,
  DeclarationFiscaleResumeDto,
  StatutDossierFiscal,
  TypeImpotFiscal
} from '../models/gestimmo.models';

import { DeclarationsFiscalesService } from '../services/declarations-fiscales.service';

@Component({
  selector: 'app-dossiersfiscaux',
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    DialogModule,
    TagModule,
    ToastModule,
    ConfirmDialogModule,
    FormsModule,
    SelectModule
  ],
  templateUrl: './dossiersfiscaux.html',
  styleUrl: './dossiersfiscaux.scss',
  providers: [MessageService, ConfirmationService]
})
export class DossiersFiscaux implements OnInit {

  private readonly service = inject(DeclarationsFiscalesService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  // ============================================================
  // DONNÉES
  // ============================================================

  dossiers: DossierFiscalDto[] = [];
  dossiersFiltres: DossierFiscalDto[] = [];

  dossierSelectionne: DossierFiscalDetailDto | null = null;

  chargement = false;
  chargementDetail = false;

  dialogueDetailVisible = false;

  miseAJourStatutId: string | null = null;

  filtreAnnee: number | null = null;
  filtreStatut: StatutDossierFiscal | null = null;

  readonly anneeCourante = new Date().getFullYear();

  readonly statuts = [
    { label: 'Ouvert', value: StatutDossierFiscal.Ouvert },
    {
      label: 'En cours de vérification',
      value: StatutDossierFiscal.EnCoursDeVerification
    },
    { label: 'Clôturé', value: StatutDossierFiscal.Cloture }
  ];

  // ============================================================
  // INITIALISATION
  // ============================================================

  ngOnInit(): void {
    this.chargerDossiers();
  }

  // ============================================================
  // CHARGEMENT DES DOSSIERS
  // ============================================================

  chargerDossiers(): void {

    if (this.chargement) {
      return;
    }

    this.chargement = true;

    this.service.getDossiers().subscribe({

      next: (resultat) => {

        this.dossiers = Array.isArray(resultat)
          ? resultat
          : [];

        this.appliquerFiltres();

        this.chargement = false;

        if (!Array.isArray(resultat)) {
          this.messageService.add({
            severity: 'error',
            summary: 'Format de réponse invalide',
            detail: 'L’API des dossiers fiscaux ne renvoie pas une liste.'
          });
        }
      },

      error: (erreur: HttpErrorResponse) => {

        this.chargement = false;

        this.afficherErreur(
          erreur,
          'Impossible de charger les dossiers fiscaux.'
        );
      }
    });
  }

  // ============================================================
  // FILTRES
  // ============================================================

  appliquerFiltres(): void {

    this.dossiersFiltres = this.dossiers.filter(dossier => {

      return (
        (
          this.filtreAnnee === null ||
          dossier.anneeFiscale === this.filtreAnnee
        ) &&
        (
          this.filtreStatut === null ||
          dossier.statut === this.filtreStatut
        )
      );
    });
  }

  reinitialiserFiltres(): void {

    this.filtreAnnee = null;
    this.filtreStatut = null;

    this.appliquerFiltres();
  }

  // ============================================================
  // CONSULTATION D'UN DOSSIER
  // ============================================================

  ouvrirDetail(dossier: DossierFiscalDto): void {

    this.dossierSelectionne = null;
    this.dialogueDetailVisible = true;
    this.chargementDetail = true;

    this.service.getDossierById(dossier.id).subscribe({

      next: (resultat) => {

        this.dossierSelectionne = resultat;
        this.chargementDetail = false;
      },

      error: (erreur: HttpErrorResponse) => {

        this.chargementDetail = false;
        this.dialogueDetailVisible = false;

        this.afficherErreur(
          erreur,
          'Impossible de consulter le dossier fiscal.'
        );
      }
    });
  }

  // ============================================================
  // CHANGEMENT DE STATUT
  // ============================================================

  demanderChangementStatut(dossier: DossierFiscalDto): void {

    if (
      this.miseAJourStatutId !== null ||
      dossier.statut === StatutDossierFiscal.Cloture
    ) {
      return;
    }

    const nouveauStatut =
      dossier.statut === StatutDossierFiscal.Ouvert
        ? StatutDossierFiscal.EnCoursDeVerification
        : StatutDossierFiscal.Cloture;

    const libelleNouveauStatut =
      this.libelleStatut(nouveauStatut);

    this.confirmationService.confirm({

      header: 'Confirmation du changement de statut',

      message: nouveauStatut === StatutDossierFiscal.Cloture
        ? `Voulez-vous clôturer le dossier fiscal ${dossier.anneeFiscale} ? Cette opération ne pourra pas être annulée depuis cette interface.`
        : `Voulez-vous faire passer le dossier fiscal ${dossier.anneeFiscale} au statut « ${libelleNouveauStatut} » ?`,

      icon: 'pi pi-exclamation-triangle',

      acceptLabel: 'Confirmer',
      rejectLabel: 'Annuler',

      accept: () => this.modifierStatut(dossier, nouveauStatut)
    });
  }

  private modifierStatut(
    dossier: DossierFiscalDto,
    statut: StatutDossierFiscal
  ): void {

    if (this.miseAJourStatutId !== null) {
      return;
    }

    this.miseAJourStatutId = dossier.id;

    this.service.modifierStatutDossier(
      dossier.id,
      statut
    ).subscribe({

      next: (resultat) => {

        this.miseAJourStatutId = null;

        const index = this.dossiers.findIndex(
          element => element.id === dossier.id
        );

        if (index !== -1) {
          this.dossiers[index] = resultat;
        }

        this.appliquerFiltres();

        this.messageService.add({
          severity: 'success',
          summary: 'Succès',
          detail: `Le dossier fiscal est maintenant au statut « ${this.libelleStatut(statut)} ».`
        });

        // Si le dossier est ouvert dans le dialogue,
        // on recharge ses détails pour actualiser son statut.
        if (this.dossierSelectionne?.id === dossier.id) {
          this.rafraichirDetail(dossier.id);
        }
      },

      error: (erreur: HttpErrorResponse) => {

        this.miseAJourStatutId = null;

        this.afficherErreur(
          erreur,
          'Impossible de modifier le statut du dossier fiscal.'
        );
      }
    });
  }

  private rafraichirDetail(id: string): void {

    this.service.getDossierById(id).subscribe({

      next: (resultat) => {
        this.dossierSelectionne = resultat;
      },

      error: (erreur: HttpErrorResponse) => {
        this.afficherErreur(
          erreur,
          'Le statut a été modifié, mais les détails du dossier n’ont pas pu être actualisés.'
        );
      }
    });
  }

  // ============================================================
  // LIBELLÉS
  // ============================================================

  libelleStatut(statut: StatutDossierFiscal): string {

    switch (statut) {

      case StatutDossierFiscal.Ouvert:
        return 'Ouvert';

      case StatutDossierFiscal.EnCoursDeVerification:
        return 'En cours de vérification';

      case StatutDossierFiscal.Cloture:
        return 'Clôturé';

      default:
        return 'Inconnu';
    }
  }

  severiteStatut(
    statut: StatutDossierFiscal
  ): 'success' | 'info' | 'warn' | 'secondary' {

    switch (statut) {

      case StatutDossierFiscal.Ouvert:
        return 'info';

      case StatutDossierFiscal.EnCoursDeVerification:
        return 'warn';

      case StatutDossierFiscal.Cloture:
        return 'success';

      default:
        return 'secondary';
    }
  }

  libelleTypeImpot(type: TypeImpotFiscal): string {

    switch (type) {

      case TypeImpotFiscal.ProprieteFonciere:
        return 'Propriété foncière';

      case TypeImpotFiscal.RevenusFonciers:
        return 'Revenus fonciers';

      case TypeImpotFiscal.PrecompteSurLoyers:
        return 'Précompte sur loyers';

      case TypeImpotFiscal.IRPP:
        return 'IRPP';

      case TypeImpotFiscal.ImpotSocietes:
        return 'Impôt sur les sociétés';

      case TypeImpotFiscal.PlusValueImmobiliere:
        return 'Plus-value immobilière';

      case TypeImpotFiscal.DroitsEnregistrement:
        return 'Droits d’enregistrement';

      case TypeImpotFiscal.TVA:
        return 'TVA';

      case TypeImpotFiscal.Autre:
        return 'Autre';

      default:
        return 'Non défini';
    }
  }

  // ============================================================
  // FORMATAGE
  // ============================================================

  formaterMontant(montant: number | null | undefined): string {

    if (montant === null || montant === undefined) {
      return '—';
    }

    return new Intl.NumberFormat('fr-FR', {
      minimumFractionDigits: 0,
      maximumFractionDigits: 2
    }).format(montant) + ' FCFA';
  }

  formaterDate(date: string | null | undefined): string {

    if (!date) {
      return '—';
    }

    const valeur = new Date(date);

    if (Number.isNaN(valeur.getTime())) {
      return '—';
    }

    return new Intl.DateTimeFormat('fr-FR').format(valeur);
  }

  montantDeclaration(
    declaration: DeclarationFiscaleResumeDto
  ): number {

    return declaration.soldeImpot ?? declaration.montantImpot;
  }

  // ============================================================
  // INDICATEURS
  // ============================================================

  get nombreDossiersOuverts(): number {

    return this.dossiers.filter(
      dossier => dossier.statut === StatutDossierFiscal.Ouvert
    ).length;
  }

  get nombreDossiersEnVerification(): number {

    return this.dossiers.filter(
      dossier =>
        dossier.statut === StatutDossierFiscal.EnCoursDeVerification
    ).length;
  }

  get nombreDossiersClotures(): number {

    return this.dossiers.filter(
      dossier => dossier.statut === StatutDossierFiscal.Cloture
    ).length;
  }

  get nombreDeclarations(): number {

    return this.dossiers.reduce(
      (total, dossier) => total + dossier.nombreDeclarations,
      0
    );
  }

  // ============================================================
  // ACTIONS DISPONIBLES
  // ============================================================

  peutPasserEnVerification(dossier: DossierFiscalDto): boolean {

    return dossier.statut === StatutDossierFiscal.Ouvert;
  }

  peutCloturer(dossier: DossierFiscalDto): boolean {

    return dossier.statut === StatutDossierFiscal.EnCoursDeVerification;
  }

  // ============================================================
  // GESTION DES ERREURS
  // ============================================================

  private afficherErreur(
    erreur: HttpErrorResponse,
    messageParDefaut: string
  ): void {

    const message =
      erreur.error?.message ??
      erreur.error?.Message ??
      erreur.error?.title ??
      messageParDefaut;

    this.messageService.add({

      severity: 'error',

      summary:
        erreur.status === 403
          ? 'Accès refusé'
          : erreur.status === 401
            ? 'Authentification requise'
            : 'Erreur',

      detail: message
    });
  }
}
