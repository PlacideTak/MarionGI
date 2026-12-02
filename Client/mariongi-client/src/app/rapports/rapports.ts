import {
  ChangeDetectorRef,
  Component,
  OnInit,
  inject,
  signal
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { MessageService } from 'primeng/api';

// ============================================================
// IMPORTS PRIMENG
// ============================================================

import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { TableModule } from 'primeng/table';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';

// ============================================================
// SERVICES
// ============================================================

import { RapportsService } from '../services/rapports.service';
import { UtilisateursService } from '../services/utilisateurs.service';

// ============================================================
// MODELS
// ============================================================

import {
  UtilisateurDto,
  RoleUtilisateur
} from '../models/gestimmo.models';

// ============================================================
// COMPOSANT
// ============================================================

@Component({
  selector: 'app-rapports',

  standalone: true,

  imports: [
    CommonModule,
    FormsModule,

    ButtonModule,
    CardModule,
    DialogModule,
    TableModule,
    SelectModule,
    ToastModule
  ],

  providers: [
    MessageService
  ],

  templateUrl: './rapports.html',
  styleUrls: ['./rapports.scss']
})
export class Rapports implements OnInit {

  // ==========================================================
  // SERVICES
  // ==========================================================

  private readonly rapportsService =
    inject(RapportsService);

  private readonly messageService =
    inject(MessageService);

  private readonly utilisateurService =
    inject(UtilisateursService);

  private readonly cdr =
    inject(ChangeDetectorRef);

  paramDateRapport?: string;

  // ==========================================================
  // ÉTAT
  // ==========================================================

  readonly isLoading = signal<boolean>(false);

  rapportActifTitre = '';

  /**
 * Types :
 * - encaissements
 * - historique-locataire
 * - contrats
 * - impayes
 * - rentabilite
 * - etat-locatif
 */
  typeRapportActif = '';

  donneesRapport: any[] = [];

  donneesBrutesGlobales: any = null;


  // ==========================================================
  // LOCATAIRES
  // ==========================================================

  locataires: {
    label: string;
    value: string;
  }[] = [];

  LocataireId: string | null = null;


  // ==========================================================
  // MODALE PARAMÈTRES
  // ==========================================================

  displayModalParametres = false;

  titreModalParametres = '';

  rapportCibleParametres = '';

  filtreLocataire = '';

  paramDateDebut?: string;

  paramDateFin?: string;


  // ==========================================================
  // INITIALISATION
  // ==========================================================

  ngOnInit(): void {
    this.chargerLocataires();
  }


  // ==========================================================
  // CHARGEMENT DES LOCATAIRES
  // ==========================================================

  chargerLocataires(): void {

    this.utilisateurService.getUtilisateurs().subscribe({

      next: (data: UtilisateurDto[]) => {

        this.locataires = data
          .filter(
            (u: UtilisateurDto) =>
              u.role === RoleUtilisateur.Locataire
          )
          .map(
            (u: UtilisateurDto) => ({
              label: `${u.prenom} ${u.nom} (${u.email})`,
              value: u.id
            })
          );

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur chargement locataires :',
          err
        );

        this.locataires = [];

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger la liste des locataires.'
        });

        this.cdr.detectChanges();
      }
    });
  }


  // ==========================================================
  // FILTRE DES LOCATAIRES
  // ==========================================================

  get locatairesFiltres(): {
    label: string;
    value: string;
  }[] {

    if (
      !this.filtreLocataire ||
      this.filtreLocataire.trim() === ''
    ) {
      return this.locataires;
    }

    const recherche =
      this.filtreLocataire.trim().toLowerCase();

    return this.locataires.filter(
      loc =>
        loc.label.toLowerCase().includes(recherche)
    );
  }


  // ==========================================================
  // ROUTAGE DES RAPPORTS
  // ==========================================================

  executerRapport(type: string): void {

    this.typeRapportActif = type;

    this.rapportActifTitre = '';

    this.donneesRapport = [];

    this.donneesBrutesGlobales = null;

    switch (type) {

      // --------------------------------------------------------
      // ENCAISSEMENTS
      // --------------------------------------------------------

      case 'encaissements':

        this.titreModalParametres =
          'Choix de la période';

        this.rapportCibleParametres =
          'encaissements';

        this.paramDateDebut = undefined;
        this.paramDateFin = undefined;

        this.displayModalParametres = true;

        break;


      // --------------------------------------------------------
      // HISTORIQUE LOCATAIRE
      // --------------------------------------------------------

      case 'historique-locataire':

        this.titreModalParametres =
          'Paiements d’un locataire';

        this.rapportCibleParametres =
          'historique-locataire';

        this.LocataireId = null;

        this.filtreLocataire = '';

        this.displayModalParametres = true;

        break;


      // --------------------------------------------------------
      // CONTRATS
      // --------------------------------------------------------

      case 'contrats':

        this.chargerRapportContrats();

        break;


      // --------------------------------------------------------
      // IMPAYÉS
      // --------------------------------------------------------

      case 'impayes':

        this.chargerRapportImpayes();

        break;


      // --------------------------------------------------------
      // RENTABILITÉ DES BIENS
      // --------------------------------------------------------

      case 'rentabilite':

        this.titreModalParametres =
          'Période du rapport de rentabilité';

        this.rapportCibleParametres =
          'rentabilite';

        this.paramDateDebut = undefined;
        this.paramDateFin = undefined;

        this.displayModalParametres = true;
      break;
        // --------------------------------------------------------
      // ÉTAT LOCATIF DES BIENS
      // --------------------------------------------------------

      case 'etat-locatif':

        this.titreModalParametres =
          'Date du rapport d’état locatif';

        this.rapportCibleParametres =
          'etat-locatif';

        this.paramDateRapport =
          this.getDateFichier();

        this.displayModalParametres = true;

        break;


      // --------------------------------------------------------
      // RAPPORT INCONNU
      // --------------------------------------------------------

      default:

        console.warn(
          'Type de rapport inconnu :',
          type
        );

        break;
    }
  }


  // ==========================================================
  // VALIDATION DES DATES
  // ==========================================================

  private datesValides(): boolean {

    if (
      !this.paramDateDebut ||
      !this.paramDateFin
    ) {

      this.messageService.add({
        severity: 'warn',
        summary: 'Champs requis',
        detail:
          'Veuillez renseigner la date de début et la date de fin.'
      });

      return false;
    }

    const dateRegex =
      /^\d{4}-\d{2}-\d{2}$/;

    if (
      !dateRegex.test(this.paramDateDebut) ||
      !dateRegex.test(this.paramDateFin)
    ) {

      this.messageService.add({
        severity: 'warn',
        summary: 'Format invalide',
        detail:
          'Les dates doivent être au format AAAA-MM-JJ.'
      });

      return false;
    }

    if (
      this.paramDateDebut > this.paramDateFin
    ) {

      this.messageService.add({
        severity: 'warn',
        summary: 'Dates incohérentes',
        detail:
          'La date de début ne peut pas être supérieure à la date de fin.'
      });

      return false;
    }

    return true;
  }


  // ==========================================================
  // VALIDATION DE LA MODALE
  // ==========================================================

  validerParametresModal(): void {

    // ========================================================
    // 1. ENCAISSEMENTS
    // ========================================================

    if (
      this.rapportCibleParametres === 'encaissements'
    ) {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;

      this.isLoading.set(true);

      const dateDebut = this.paramDateDebut!;
      const dateFin = this.paramDateFin!;

      this.rapportsService
        .getEncaissementsParMode(
          dateDebut,
          dateFin
        )
        .subscribe({

          next: (data) => {

            this.donneesBrutesGlobales = data;

            this.donneesRapport =
              data?.parMode ?? [];

            this.rapportActifTitre =
              'Encaissements par mode de paiement';

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail:
                'Le rapport des encaissements a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {

            console.error(
              'Erreur encaissements :',
              err
            );

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail:
                'Impossible de charger le rapport des encaissements.'
            });
          }
        });

        
      return;
    }


    // ========================================================
    // 2. HISTORIQUE LOCATAIRE
    // ========================================================

    if (
      this.rapportCibleParametres ===
      'historique-locataire'
    ) {

      if (
        !this.LocataireId ||
        this.LocataireId.trim() === ''
      ) {

        this.messageService.add({
          severity: 'warn',
          summary: 'Locataire requis',
          detail:
            'Veuillez sélectionner un locataire avant de générer le rapport.'
        });

        return;
      }

      this.displayModalParametres = false;

      this.isLoading.set(true);

      this.rapportsService
        .getHistoriquePaiementsLocataire(
          this.LocataireId
        )
        .subscribe({

          next: (data) => {

            this.donneesBrutesGlobales = data;

            this.donneesRapport =
              data?.historique ?? [];

            const nomLocataire =
              [
                data?.locataire?.prenom,
                data?.locataire?.nom
              ]
                .filter(Boolean)
                .join(' ');

            this.rapportActifTitre =
              `Historique des paiements - ${
                nomLocataire || 'Locataire'
              }`;

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail:
                'L’historique du locataire a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {

            console.error(
              'Erreur historique locataire :',
              err
            );

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail:
                'Impossible de charger l’historique du locataire.'
            });
          }
        });

      return;
    }


    // ========================================================
    // 3. RENTABILITÉ DES BIENS
    // ========================================================

    if (
      this.rapportCibleParametres === 'rentabilite'
    ) {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;

      this.isLoading.set(true);

      const dateDebut = this.paramDateDebut!;
      const dateFin = this.paramDateFin!;

      this.rapportsService
        .getRapportRentabilite(
          dateDebut,
          dateFin
        )
        .subscribe({

          next: (data) => {

            this.donneesBrutesGlobales = data;

            this.donneesRapport =
              data?.biens ?? [];

            this.rapportActifTitre =
              'Rapport de rentabilité des biens immobiliers';

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail:
                'Le rapport de rentabilité a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {

            console.error(
              'Erreur rapport rentabilité :',
              err
            );

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail:
                'Impossible de charger le rapport de rentabilité.'
            });
          }
        });

      return;
    }
 

    // ========================================================
// 4. RAPPORT D'ÉTAT LOCATIF
// ========================================================

if (
  this.rapportCibleParametres === 'etat-locatif'
) {

  if (!this.paramDateRapport) {

    this.messageService.add({
      severity: 'warn',
      summary: 'Date requise',
      detail: 'Veuillez sélectionner la date du rapport.'
    });

    return;
  }

  const dateRegex = /^\d{4}-\d{2}-\d{2}$/;

  if (!dateRegex.test(this.paramDateRapport)) {

    this.messageService.add({
      severity: 'warn',
      summary: 'Format invalide',
      detail: 'La date doit être au format AAAA-MM-JJ.'
    });

    return;
  }

  this.displayModalParametres = false;

  this.isLoading.set(true);

  this.rapportsService
    .getRapportEtatLocatif(this.paramDateRapport)
    .subscribe({

      next: (data) => {

        this.donneesBrutesGlobales = data;

        this.donneesRapport = data?.biens ?? [];

        this.rapportActifTitre =
          'Rapport d’état locatif des biens immobiliers';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail:
            'Le rapport d’état locatif a été chargé avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur rapport état locatif :',
          err
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de charger le rapport d’état locatif.'
        });

        this.cdr.detectChanges();
      }
    });

  return;
}
  }


  

  // ==========================================================
  // RAPPORT DES CONTRATS
  // ==========================================================

  chargerRapportContrats(): void {

    this.isLoading.set(true);

    this.rapportsService
      .getRapportContrats()
      .subscribe({

        next: (data) => {

          this.donneesRapport = data ?? [];

          this.donneesBrutesGlobales = data ?? [];

          this.rapportActifTitre =
            'Tableau de tous les contrats';

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Rapport généré',
            detail:
              'La liste des contrats a été chargée avec succès.'
          });
        },

        error: (err: unknown) => {

          console.error(
            'Erreur rapport contrats :',
            err
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de charger le rapport des contrats.'
          });
        }
      });
  }


  // ==========================================================
  // RAPPORT DES IMPAYÉS
  // ==========================================================

  chargerRapportImpayes(): void {

    this.isLoading.set(true);

    this.rapportsService
      .getRapportImpayes()
      .subscribe({

        next: (data) => {

          this.donneesRapport =
            data?.impayes ?? [];

          this.donneesBrutesGlobales =
            data;

          this.rapportActifTitre =
            'Liste des impayés après expiration du délai de tolérance';

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Rapport généré',
            detail:
              'Le rapport des impayés a été chargé avec succès.'
          });
        },

        error: (err: unknown) => {

          console.error(
            'Erreur rapport impayés :',
            err
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de charger le rapport des impayés.'
          });
        }
      });
  }


  // ==========================================================
  // EXPORT PDF
  // ==========================================================


telechargerPdf(): void {

  if (!this.typeRapportActif) {

    this.messageService.add({
      severity: 'warn',
      summary: 'Attention',
      detail:
        'Veuillez d’abord générer un rapport.'
    });

    return;
  }

  const payload =
    this.donneesBrutesGlobales ??
    this.donneesRapport;

  if (
    payload === null ||
    payload === undefined
  ) {

    this.messageService.add({
      severity: 'warn',
      summary: 'Attention',
      detail:
        'Aucune donnée à exporter.'
    });

    return;
  }

  this.isLoading.set(true);


  // ========================================================
  // PDF SPÉCIFIQUE : RENTABILITÉ
  // ========================================================

  if (
    this.typeRapportActif === 'rentabilite'
  ) {

    if (
      !this.paramDateDebut ||
      !this.paramDateFin
    ) {

      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Période manquante',
        detail:
          'Les dates du rapport de rentabilité sont introuvables.'
      });

      return;
    }

    this.rapportsService
      .telechargerRapportRentabilitePdf(
        this.paramDateDebut,
        this.paramDateFin
      )
      .subscribe({

        next: (blob: Blob) => {

          this.telechargerBlob(
            blob,
            `Rapport_Rentabilite_${this.getDateFichier()}.pdf`
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Export terminé',
            detail:
              'Le rapport de rentabilité PDF a été généré avec succès.'
          });
        },

        error: (err: unknown) => {

          console.error(
            'Erreur téléchargement PDF rentabilité :',
            err
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de générer le PDF de rentabilité.'
          });
        }
      });

    return;
  }


  // ========================================================
  // PDF SPÉCIFIQUE : ÉTAT LOCATIF
  // ========================================================

  if (
    this.typeRapportActif === 'etat-locatif'
  ) {

    if (
      !this.paramDateRapport ||
      !/^\d{4}-\d{2}-\d{2}$/.test(this.paramDateRapport)
    ) {

      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Date manquante',
        detail:
          'La date du rapport d’état locatif est introuvable.'
      });

      return;
    }

    this.rapportsService
      .telechargerRapportEtatLocatifPdf(
        this.paramDateRapport
      )
      .subscribe({

        next: (blob: Blob) => {

          this.telechargerBlob(
            blob,
            `Etat_Locatif_${this.paramDateRapport}.pdf`
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Export terminé',
            detail:
              'Le rapport d’état locatif PDF a été généré avec succès.'
          });
        },

        error: (err: unknown) => {

          console.error(
            'Erreur téléchargement PDF état locatif :',
            err
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de générer le PDF de l’état locatif.'
          });
        }
      });

    return;
  }


  // ========================================================
  // EXPORT PDF DES AUTRES RAPPORTS
  // ========================================================

  this.rapportsService
    .telechargerRapportPdf(
      this.typeRapportActif,
      this.rapportActifTitre,
      payload
    )
    .subscribe({

      next: (blob: Blob) => {

        this.telechargerBlob(
          blob,
          `Rapport_${this.typeRapportActif}_${this.getDateFichier()}.pdf`
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Export terminé',
          detail:
            'Le rapport PDF a été généré avec succès.'
        });
      },

      error: (err: unknown) => {

        console.error(
          'Erreur téléchargement PDF :',
          err
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de générer le fichier PDF.'
        });
      }
    });
}


  // ==========================================================
  // TÉLÉCHARGEMENT DU BLOB
  // ==========================================================

  private telechargerBlob(
    blob: Blob,
    nomFichier: string
  ): void {

    const url =
      window.URL.createObjectURL(blob);

    const link =
      document.createElement('a');

    link.href = url;

    link.download = nomFichier;

    document.body.appendChild(link);

    link.click();

    document.body.removeChild(link);

    window.URL.revokeObjectURL(url);
  }


  // ==========================================================
  // DATE POUR LE NOM DU FICHIER
  // ==========================================================

  private getDateFichier(): string {

    const maintenant = new Date();

    const annee =
      maintenant.getFullYear();

    const mois =
      String(
        maintenant.getMonth() + 1
      ).padStart(2, '0');

    const jour =
      String(
        maintenant.getDate()
      ).padStart(2, '0');

    return `${annee}-${mois}-${jour}`;
  }
}
