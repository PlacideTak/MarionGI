
import {
  Component,
  OnInit,
  inject
} from '@angular/core';

import {
  HttpErrorResponse
} from '@angular/common/http';

import {
  CommonModule,
  DatePipe
} from '@angular/common';

import {
  FormsModule
} from '@angular/forms';

import {
  ActivatedRoute
} from '@angular/router';

import {
  TableModule
} from 'primeng/table';

import {
  ButtonModule
} from 'primeng/button';

import {
  InputTextModule
} from 'primeng/inputtext';

import {
  SelectModule
} from 'primeng/select';

import {
  TagModule
} from 'primeng/tag';

import {
  TooltipModule
} from 'primeng/tooltip';

import {
  PaiementListItem,
  ModePaiement,
  StatutTransaction,
  TypePaiement
} from '../models/gestimmo.models';

import {
  PaiementsService,
  ReessayerPaiementRequest
} from '../services/paiements.service';


@Component({
  selector: 'app-paiements-list',
  standalone: true,

  imports: [
    CommonModule,
    DatePipe,
    FormsModule,
    TableModule,
    ButtonModule,
    InputTextModule,
    SelectModule,
    TagModule,
    TooltipModule
  ],

  templateUrl: './paiements.html',
  styleUrls: ['./paiements.scss']
})
export class Paiements implements OnInit {

  // =========================================================
  // SERVICES
  // =========================================================

  private readonly paiementsService =
    inject(PaiementsService);

  private readonly route =
    inject(ActivatedRoute);


  // =========================================================
  // DONNÉES
  // =========================================================

  paiements: PaiementListItem[] = [];

  paiementsFiltres: PaiementListItem[] = [];

  chargementEnCours = true;


  // =========================================================
  // CONTRAT SÉLECTIONNÉ
  // =========================================================

  contratId: string | null = null;

  modeContrat = false;


  // =========================================================
  // FILTRES
  // =========================================================

  filtreTexte = '';

  filtreTypePaiement?: TypePaiement;

  filtreStatut?: StatutTransaction;

  filtreMode?: ModePaiement;


  // =========================================================
  // ENUMS EXPOSÉS AU TEMPLATE
  // =========================================================

  readonly StatutTransaction = StatutTransaction;

  readonly ModePaiement = ModePaiement;

  readonly TypePaiement = TypePaiement;


  // =========================================================
  // OPTIONS TYPE DE PAIEMENT
  // =========================================================

  readonly typesPaiementOptions = [
    {
      label: 'Loyer',
      value: TypePaiement.Loyer
    },
    {
      label: 'Charges locatives',
      value: TypePaiement.ChargesLocatives
    },
    {
      label: 'Caution',
      value: TypePaiement.Caution
    },
    {
      label: 'Autre',
      value: TypePaiement.Autre
    }
  ];


  // =========================================================
  // OPTIONS STATUT
  // =========================================================

  readonly statutsOptions = [
    {
      label: 'En attente',
      value: StatutTransaction.EnAttente
    },
    {
      label: 'Confirmé',
      value: StatutTransaction.Confirme
    },
    {
      label: 'Échoué',
      value: StatutTransaction.Echoue
    }
  ];


  // =========================================================
  // OPTIONS MODE DE PAIEMENT
  // =========================================================

  readonly modesOptions = [
    {
      label: 'Orange Money',
      value: ModePaiement.OrangeMoney
    },
    {
      label: 'MTN Money',
      value: ModePaiement.MtnMoney
    },
    {
      label: 'Espèces',
      value: ModePaiement.Especes
    },
    {
      label: 'M2U',
      value: ModePaiement.M2u
    },
    {
      label: 'SARAH Money',
      value: ModePaiement.SaraMoney
    }
  ];


  // =========================================================
  // NOUVELLE TENTATIVE DE PAIEMENT
  // =========================================================

  paiementSelectionnePourReessai: PaiementListItem | null = null;

  modePaiementReessai: ModePaiement =
    ModePaiement.OrangeMoney;

  telephoneReessai = '';

  paiementEnReessaiId: string | null = null;

  messageErreurReessai = '';

  readonly modesReessaiOptions = [
    {
      label: 'Orange Money',
      value: ModePaiement.OrangeMoney
    },
    {
      label: 'MTN Money',
      value: ModePaiement.MtnMoney
    }
  ];


  // =========================================================
  // INITIALISATION
  // =========================================================

  ngOnInit(): void {

    this.route.queryParamMap.subscribe(params => {

      this.contratId = params.get('contratId');

      this.modeContrat = !!this.contratId;

      this.chargerPaiements();
    });
  }


  // =========================================================
  // NORMALISER LE STATUT REÇU DE L'API
  // =========================================================

  normaliserStatutPourAffichage(
  statut: StatutTransaction
): 'attente' | 'echoue' | 'autre' {

  const statutNormalise = this.normaliserStatut(statut);

  if (statutNormalise === StatutTransaction.EnAttente) {
    return 'attente';
  }

  if (statutNormalise === StatutTransaction.Echoue) {
    return 'echoue';
  }

  return 'autre';
}

  private normaliserStatut(
    statut: unknown
  ): StatutTransaction | null {

    if (statut === null || statut === undefined) {
      return null;
    }

    // Cas d'un statut numérique : 1, 2 ou 3.
    const valeurNumerique = Number(statut);

    if (
      !Number.isNaN(valeurNumerique) &&
      Number.isInteger(valeurNumerique)
    ) {

      switch (valeurNumerique) {

        case StatutTransaction.EnAttente:
          return StatutTransaction.EnAttente;

        case StatutTransaction.Confirme:
          return StatutTransaction.Confirme;

        case StatutTransaction.Echoue:
          return StatutTransaction.Echoue;

        default:
          return null;
      }
    }

    // Cas d'un statut textuel.
    const valeurTexte = String(statut)
      .trim()
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '');

    switch (valeurTexte) {

      case 'enattente':
      case 'en attente':
      case 'pending':
        return StatutTransaction.EnAttente;

      case 'confirme':
      case 'confirmee':
      case 'confirmed':
      case 'successful':
      case 'success':
        return StatutTransaction.Confirme;

      case 'echoue':
      case 'echouee':
      case 'echec':
      case 'failed':
      case 'failure':
        return StatutTransaction.Echoue;

      default:
        return null;
    }
  }


  // =========================================================
  // VÉRIFIER SI UN PAIEMENT EST ÉCHOUÉ
  // =========================================================

  isPaiementEchoue(
    paiement: PaiementListItem
  ): boolean {

    return this.normaliserStatut(paiement.statut) ===
      StatutTransaction.Echoue;
  }


  // =========================================================
  // VÉRIFIER SI UN PAIEMENT EST CONFIRMÉ
  // =========================================================

  isPaiementConfirme(
    paiement: PaiementListItem
  ): boolean {

    return this.normaliserStatut(paiement.statut) ===
      StatutTransaction.Confirme;
  }


  // =========================================================
  // STATISTIQUES DES PAIEMENTS
  // =========================================================

  get totalPaiements(): number {

    return this.paiements.length;
  }


  get nombrePaiementsEnAttente(): number {

    return this.paiements.filter(
      p => this.normaliserStatut(p.statut) ===
        StatutTransaction.EnAttente
    ).length;
  }


  get nombrePaiementsConfirmes(): number {

    return this.paiements.filter(
      p => this.isPaiementConfirme(p)
    ).length;
  }


  get nombrePaiementsEchoues(): number {

    return this.paiements.filter(
      p => this.isPaiementEchoue(p)
    ).length;
  }


  // =========================================================
  // LIBELLÉ DU TYPE DE PAIEMENT
  // =========================================================

  getLibelleTypePaiement(
    type: TypePaiement
  ): string {

    switch (type) {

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
  // CLASSE CSS DU TYPE DE PAIEMENT
  // =========================================================

  getClasseTypePaiement(
    type: TypePaiement
  ): string {

    switch (type) {

      case TypePaiement.Loyer:
        return 'paiement-type-loyer';

      case TypePaiement.ChargesLocatives:
        return 'paiement-type-charges';

      case TypePaiement.Caution:
        return 'paiement-type-caution';

      case TypePaiement.Autre:
        return 'paiement-type-autre';

      default:
        return 'paiement-type-inconnu';
    }
  }


  // =========================================================
  // MONTANT DÉTAILLÉ SELON LE TYPE DE PAIEMENT
  // =========================================================

  getMontantDetail(
    paiement: PaiementListItem
  ): number | null {

    switch (paiement.typePaiement) {

      case TypePaiement.Loyer:
        return paiement.montantLoyerEncaisse ?? null;

      case TypePaiement.ChargesLocatives:
        return paiement.montantChargesLocativesEncaisse ?? null;

      default:
        return null;
    }
  }


  // =========================================================
  // CHARGER LES PAIEMENTS
  // =========================================================

  chargerPaiements(): void {

    this.chargementEnCours = true;

    this.paiementsService
      .getPaiements()
      .subscribe({

        next: (data: PaiementListItem[]) => {

          this.paiements = data ?? [];

          // Filtrage par contrat si nécessaire.
          if (this.contratId) {

            this.paiements = this.paiements.filter(
              p => p.contratId === this.contratId
            );
          }

          this.appliquerFiltres();

          this.chargementEnCours = false;

          // Diagnostic temporaire des statuts reçus.
          console.table(
            this.paiements.map(p => ({
              quittance: p.numeroQuittance,
              statutRecu: p.statut,
              statutNormalise: this.normaliserStatut(p.statut),
              paiementEchoue: this.isPaiementEchoue(p)
            }))
          );
        },

        error: (err: unknown) => {

          console.error(
            'Erreur lors du chargement des paiements :',
            err
          );

          this.paiements = [];

          this.paiementsFiltres = [];

          this.chargementEnCours = false;
        }
      });
  }


  // =========================================================
  // FILTRER LES PAIEMENTS
  // =========================================================

  appliquerFiltres(): void {

    const texte = this.filtreTexte
      .trim()
      .toLowerCase();

    this.paiementsFiltres = this.paiements.filter(p => {

      // Recherche textuelle.
      const matchTexte =

        !texte ||

        (
          p.numeroQuittance
            ?.toLowerCase()
            .includes(texte) ?? false
        ) ||

        (
          p.bienReference
            ?.toLowerCase()
            .includes(texte) ?? false
        ) ||

        (
          p.bienNom
            ?.toLowerCase()
            .includes(texte) ?? false
        ) ||

        (
          p.uniteReference
            ?.toLowerCase()
            .includes(texte) ?? false
        ) ||

        (
          p.locataireNom
            ?.toLowerCase()
            .includes(texte) ?? false
        ) ||

        this.getLibelleTypePaiement(p.typePaiement)
          .toLowerCase()
          .includes(texte);


      // Filtre par type de paiement.
      const matchTypePaiement =

        this.filtreTypePaiement == null ||

        p.typePaiement === this.filtreTypePaiement;


      // Filtre par statut.
      const matchStatut =

        this.filtreStatut == null ||

        this.normaliserStatut(p.statut) ===
          this.normaliserStatut(this.filtreStatut);


      // Filtre par mode de paiement.
      const matchMode =

        this.filtreMode == null ||

        p.mode === this.filtreMode;


      return (
        matchTexte &&
        matchTypePaiement &&
        matchStatut &&
        matchMode
      );
    });
  }


  // =========================================================
  // RÉINITIALISER LES FILTRES
  // =========================================================

  reinitialiserFiltres(): void {

    this.filtreTexte = '';

    this.filtreTypePaiement = undefined;

    this.filtreStatut = undefined;

    this.filtreMode = undefined;

    this.appliquerFiltres();
  }


  // =========================================================
  // TÉLÉCHARGER LA QUITTANCE
  // =========================================================

  telechargerQuittance(
    paiementId: string
  ): void {

    this.paiementsService
      .telechargerQuittanceBlob(paiementId);
  }


  // =========================================================
// NORMALISER ET VALIDER UN NUMÉRO CAMEROUNAIS
// =========================================================

private normaliserTelephoneCamerounais(
  telephone: string
): string | null {

  if (!telephone) {
    return null;
  }

  // Retirer les espaces, tirets, parenthèses et points.
  let numero = telephone
    .trim()
    .replace(/[\s().-]/g, '');

  // Retirer le signe + éventuel.
  numero = numero.replace(/^\+/, '');

  // Accepter :
  // 6XXXXXXXX
  // 2376XXXXXXXX
  if (!/^(237)?6[0-9]{8}$/.test(numero)) {
    return null;
  }

  // Ajouter l'indicatif si nécessaire.
  if (!numero.startsWith('237')) {
    numero = `237${numero}`;
  }

  return numero;
}

  // =========================================================
  // OUVRIR LE FORMULAIRE DE NOUVELLE TENTATIVE
  // =========================================================

// =========================================================
// OUVRIR LE FORMULAIRE DE NOUVELLE TENTATIVE
// =========================================================

ouvrirFormulaireReessai(
  paiement: PaiementListItem
): void {

  const statut = this.normaliserStatut(paiement.statut);

  if (
    statut !== StatutTransaction.Echoue &&
    statut !== StatutTransaction.EnAttente
  ) {
    return;
  }

  this.paiementSelectionnePourReessai = paiement;

  this.modePaiementReessai =
    paiement.mode === ModePaiement.MtnMoney
      ? ModePaiement.MtnMoney
      : ModePaiement.OrangeMoney;

  this.telephoneReessai = '';

  this.messageErreurReessai = '';
}
  // =========================================================
  // ANNULER LA NOUVELLE TENTATIVE
  // =========================================================

  annulerReessai(): void {

    if (this.paiementEnReessaiId !== null) {
      return;
    }

    this.paiementSelectionnePourReessai = null;

    this.telephoneReessai = '';

    this.messageErreurReessai = '';
  }


  // =========================================================
  // CONFIRMER ET LANCER LA NOUVELLE TENTATIVE
  // =========================================================

// =========================================================
// CONFIRMER ET LANCER LA NOUVELLE TENTATIVE
// =========================================================

confirmerReessai(): void {

  const paiement = this.paiementSelectionnePourReessai;

  if (!paiement) {
    return;
  }

  // Éviter plusieurs soumissions simultanées.
  if (this.paiementEnReessaiId !== null) {
    return;
  }

  // Accepter uniquement les paiements en attente ou échoués.
  const statut = this.normaliserStatut(paiement.statut);

  if (
    statut !== StatutTransaction.Echoue &&
    statut !== StatutTransaction.EnAttente
  ) {

    this.messageErreurReessai =
      'Ce paiement ne peut plus faire l’objet d’une nouvelle tentative.';

    return;
  }

  // Vérifier le mode de paiement.
  if (
    this.modePaiementReessai !== ModePaiement.OrangeMoney &&
    this.modePaiementReessai !== ModePaiement.MtnMoney
  ) {

    this.messageErreurReessai =
      'Veuillez sélectionner Orange Money ou MTN Money.';

    return;
  }

  // Normaliser et valider le numéro.
  const telephone =
    this.normaliserTelephoneCamerounais(this.telephoneReessai);

  if (!telephone) {

    this.messageErreurReessai =
      'Numéro invalide. Saisissez un numéro mobile camerounais valide, par exemple 699123456 ou 237699123456.';

    return;
  }

  // Construire la requête.
  const request: ReessayerPaiementRequest = {

    paiementId: paiement.id,

    modePaiement: this.modePaiementReessai,

    telephone: telephone
  };

  this.messageErreurReessai = '';

  this.paiementEnReessaiId = paiement.id;

  this.paiementsService
    .ressayerPaiement(request)
    .subscribe({

      next: (response) => {

        this.paiementEnReessaiId = null;

        if (
          !response.urlPaiement ||
          !response.urlPaiement.startsWith('https://')
        ) {

          this.messageErreurReessai =
            'Aucune URL de paiement valide n’a été retournée par le prestataire. Vérifiez le statut de votre transaction.';

          this.chargerPaiements();

          return;
        }

        // Redirection vers la page de paiement Fapshi.
        window.location.assign(response.urlPaiement);
      },

      error: (err: HttpErrorResponse) => {

        this.paiementEnReessaiId = null;

        this.messageErreurReessai =
          err.error?.message ??
          err.error?.Message ??
          err.error?.title ??
          'Impossible de relancer le paiement. Veuillez réessayer.';

        console.error(
          'Erreur lors de la nouvelle tentative de paiement :',
          err
        );
      }
    });
}

  // =========================================================
  // COULEUR DU STATUT
  // =========================================================

  getSeverity(
    statut: StatutTransaction
  ): 'success' | 'warn' | 'danger' | 'info' {

    switch (this.normaliserStatut(statut)) {

      case StatutTransaction.Confirme:
        return 'success';

      case StatutTransaction.EnAttente:
        return 'warn';

      case StatutTransaction.Echoue:
        return 'danger';

      default:
        return 'info';
    }
  }


  // =========================================================
  // LIBELLÉ DU STATUT
  // =========================================================

  getLibelleStatut(
    statut: StatutTransaction
  ): string {

    switch (this.normaliserStatut(statut)) {

      case StatutTransaction.Confirme:
        return 'Confirmé';

      case StatutTransaction.EnAttente:
        return 'En attente';

      case StatutTransaction.Echoue:
        return 'Échoué';

      default:
        return 'Inconnu';
    }
  }


  // =========================================================
  // LIBELLÉ DU MODE DE PAIEMENT
  // =========================================================

  getLibelleMode(
    mode: ModePaiement
  ): string {

    const found = this.modesOptions.find(
      m => m.value === mode
    );

    return found?.label ?? 'Autre';
  }

}
