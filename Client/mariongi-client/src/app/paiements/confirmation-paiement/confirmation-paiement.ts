import {
  Component,
  OnInit,
  inject
} from '@angular/core';

import {
  CommonModule,
  DatePipe
} from '@angular/common';

import {
  ActivatedRoute,
  Router
} from '@angular/router';

import {
  ButtonModule
} from 'primeng/button';

import {
  TagModule
} from 'primeng/tag';

import {
  PaiementConfirmation,
  PaiementsService
} from '../../services/paiements.service';

import {
  ModePaiement,
  StatutTransaction,
  TypePaiement
} from '../../models/gestimmo.models';

@Component({
  selector: 'app-confirmation-paiement',
  standalone: true,

  imports: [
    CommonModule,
    DatePipe,
    ButtonModule,
    TagModule
  ],

  templateUrl: './confirmation-paiement.html',
  styleUrls: ['./confirmation-paiement.scss']
})
export class ConfirmationPaiement implements OnInit {

  private readonly route = inject(ActivatedRoute);

  private readonly router = inject(Router);

  private readonly paiementsService = inject(PaiementsService);

  paiement: PaiementConfirmation | null = null;

  chargementEnCours = true;

  erreur: string | null = null;

  // =========================================================
  // INITIALISATION
  // =========================================================

  ngOnInit(): void {

    const paiementId =
      this.route.snapshot.paramMap.get('paiementId');

    const jeton =
      this.route.snapshot.queryParamMap.get('jeton');

    if (!paiementId || !jeton) {

      this.erreur =
        'Le lien de confirmation est incomplet ou invalide.';

      this.chargementEnCours = false;

      return;
    }

    this.chargerConfirmation(paiementId, jeton);
  }

  // =========================================================
  // CHARGER LA CONFIRMATION
  // =========================================================

  chargerConfirmation(
    paiementId: string,
    jeton: string
  ): void {

    this.chargementEnCours = true;

    this.erreur = null;

    this.paiementsService
      .getConfirmationPaiement(paiementId, jeton)
      .subscribe({

        next: (data) => {

          this.paiement = data;

          this.chargementEnCours = false;

          // Retirer le jeton de l'adresse affichée.
          // Il reste uniquement en mémoire pendant cette page.
          this.router.navigate([], {
            relativeTo: this.route,
            queryParams: {},
            replaceUrl: true
          });
        },

        error: (err) => {

          console.error(
            'Erreur lors de la récupération de la confirmation :',
            err
          );

          this.chargementEnCours = false;

          if (err.status === 401) {

            this.erreur =
              'Ce lien de confirmation est invalide ou a expiré.';

          } else if (err.status === 404) {

            this.erreur =
              'Aucune transaction correspondante n’a été trouvée.';

          } else {

            this.erreur =
              'Impossible de récupérer les informations du paiement. Veuillez réessayer.';
          }
        }
      });
  }

  // =========================================================
  // STATUT DU PAIEMENT
  // =========================================================

  get paiementConfirme(): boolean {

    return this.estStatut(
      this.paiement?.statutTransaction,
      StatutTransaction.Confirme,
      'Confirme'
    );
  }

  get paiementEchoue(): boolean {

    return this.estStatut(
      this.paiement?.statutTransaction,
      StatutTransaction.Echoue,
      'Echoue'
    );
  }

  get paiementEnAttente(): boolean {

    return this.estStatut(
      this.paiement?.statutTransaction,
      StatutTransaction.EnAttente,
      'EnAttente'
    );
  }

  private estStatut(
    valeur: number | string | undefined,
    enumValue: number,
    texte: string
  ): boolean {

    return valeur === enumValue ||
      String(valeur).toLowerCase() === texte.toLowerCase();
  }

  // =========================================================
  // LIBELLÉ DU STATUT
  // =========================================================

  get libelleStatut(): string {

    if (this.paiementConfirme) {
      return 'Paiement confirmé';
    }

    if (this.paiementEchoue) {
      return 'Paiement échoué';
    }

    if (this.paiementEnAttente) {
      return 'Paiement en attente';
    }

    return 'Statut inconnu';
  }

  get severityStatut(): 'success' | 'danger' | 'warn' | 'info' {

    if (this.paiementConfirme) {
      return 'success';
    }

    if (this.paiementEchoue) {
      return 'danger';
    }

    if (this.paiementEnAttente) {
      return 'warn';
    }

    return 'info';
  }

  // =========================================================
  // TYPE DE PAIEMENT
  // =========================================================

  get libelleTypePaiement(): string {

    switch (this.paiement?.typePaiement) {

      case TypePaiement.Loyer:
        return 'Loyer';

      case TypePaiement.ChargesLocatives:
        return 'Charges locatives';

      case TypePaiement.Caution:
        return 'Caution';

      case TypePaiement.Autre:
        return 'Autre';

      default:
        return 'Non défini';
    }
  }

  // =========================================================
  // MODE DE PAIEMENT
  // =========================================================

  get libelleModePaiement(): string {

    switch (this.paiement?.modePaiement) {

      case ModePaiement.OrangeMoney:
        return 'Orange Money';

      case ModePaiement.MtnMoney:
        return 'MTN Money';

      case ModePaiement.Especes:
        return 'Espèces';

      case ModePaiement.M2u:
        return 'M2U';

      case ModePaiement.SaraMoney:
        return 'SARAH Money';

      default:
        return 'Non défini';
    }
  }

  // =========================================================
  // DATE DU PAIEMENT
  // =========================================================

  get dateTransaction(): string | null {

    return this.paiement?.dateConfirmation ??
      this.paiement?.datePaiement ??
      null;
  }

  // =========================================================
  // RETOUR À LA CONNEXION
  // =========================================================

retournerDashboard(): void {
  this.router.navigateByUrl('/uniteslocatives');
}

  // =========================================================
  // RETOUR À LA LISTE DES PAIEMENTS
  // =========================================================

  retournerPaiements(): void {

    this.router.navigateByUrl('/paiements');
  }
}
