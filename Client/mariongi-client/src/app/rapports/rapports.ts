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
import { ChartModule } from 'primeng/chart';
// ============================================================
// SERVICES
// ============================================================

import {
  RapportsService,
  RapportChargesBiensDto,
  DetailChargeBienDto,
  RapportOccupationVacanceDto,
  OccupationBienDto,
  UniteVacanteDto,
  RapportRentabiliteDto
} from '../services/rapports.service';
import { UtilisateursService } from '../services/utilisateurs.service';
import { BiensService } from '../services/biens.service';
// ============================================================
// MODELS
// ============================================================

import {
  UtilisateurDto,
  RoleUtilisateur,
  BienDto,
  TypeUniteLocative
} from '../models/gestimmo.models';

// ============================================================
// DTO LOCAL DU RAPPORT DES CONTRATS
// ============================================================

interface RapportContratDto {
  id: string;

  uniteReference: string;

  bienNom: string;
  bienReference: string;
  bienAdresse: string;

  locataireNom: string;

  dateDebut: string;
  dateFin: string;
  dateResiliation: string | null;

  montantLoyer: number;
  montantCaution: number;

  statutContrat: string;

  estResilie: boolean;
  estExpire: boolean;

  joursAvantExpiration: number;
  joursDepuisExpiration: number;

  delaiJoursTolerance: number;
}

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
    ToastModule,
    ChartModule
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

  private readonly biensService =
  inject(BiensService);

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
  // ÉTAT GÉNÉRAL
  // ==========================================================

  readonly isLoading = signal<boolean>(false);

  rapportActifTitre = '';
  statutContratSelectionne = 'Tous';
  echeanceContratSelectionnee = 'Toutes';
  /**
   * Types :
   * - encaissements
   * - historique-locataire
   * - contrats
   * - impayes
   * - rentabilite
   * - etat-locatif
   * - charges-biens
   * - occupation-vacance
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

  // ============================================================
  // GRAPHIQUES — OCCUPATION ET VACANCE LOCATIVE
  // ============================================================

  occupationRepartitionData: any;

  occupationRepartitionOptions: any;

  occupationEvolutionData: any;

  occupationEvolutionOptions: any;

  occupationBiensData: any;

  occupationBiensOptions: any;
  readonly Math = Math;

  // ============================================================
  // GRAPHIQUES DE RENTABILITÉ
  // ============================================================

  rentabiliteSyntheseData: any;
  rentabiliteSyntheseOptions: any;

  rentabiliteResultatsData: any;
  rentabiliteResultatsOptions: any;

  rentabiliteRendementsData: any;
  rentabiliteRendementsOptions: any;

  rentabiliteChargesData: any;
  rentabiliteChargesOptions: any;

  // ==========================================================
  // FILTRES DU RAPPORT DES CONTRATS
  // ==========================================================
  readonly optionsStatutContrat = [
    { label: 'Tous les statuts', value: 'Tous' },
    { label: 'En attente', value: 'EnAttente' },
    { label: 'Actifs', value: 'Actif' },
    { label: 'Expirés', value: 'Expire' },
    { label: 'Résiliés', value: 'Resilie' }
  ];

  readonly optionsEcheanceContrat = [
    { label: 'Toutes les échéances', value: 'Toutes' },
    { label: 'À venir dans 30 jours', value: '30' },
    { label: 'À venir dans 31 à 60 jours', value: '60' },
    { label: 'À venir dans 61 à 90 jours', value: '90' },
    { label: 'Échéance dépassée', value: 'Depassee' },
    { label: 'Au-delà de 90 jours', value: 'Plus90'}
  ];

    // ==========================================================
  // FILTRES DU RAPPORT DES CHARGES ET DÉPENSES
  // ==========================================================

  dateDebutCharges?: string;
  dateFinCharges?: string;

  bienImmobilierIdCharges: string | null = null;

  /**
   * Liste des biens accessibles à l'utilisateur.
   */
  biens: {
    label: string;
    value: string;
  }[] = [];

  typeChargeSelectionne: number | null = null;

  statutPaiementCharges: 'Tous' | 'Payees' | 'Impayees' = 'Tous';

  rapportCharges: RapportChargesBiensDto | null = null;

  readonly optionsStatutPaiementCharges = [
    { label: 'Toutes les dépenses', value: 'Tous' },
    { label: 'Dépenses payées', value: 'Payees' },
    { label: 'Dépenses impayées', value: 'Impayees' }
  ];

  readonly optionsTypesCharges = [
    { label: 'Tous les types', value: null },
    { label: 'Taxe foncière', value: 1 },
    { label: 'Entretien', value: 2 },
    { label: 'Réparation', value: 3 },
    { label: 'Assurance', value: 4 },
    { label: 'Intérêts d’emprunt', value: 5 },
    { label: 'Frais de gestion', value: 6 },
    { label: 'Honoraires professionnels', value: 7 },
    { label: 'Eau', value: 8 },
    { label: 'Électricité', value: 9 },
    { label: 'Assainissement', value: 10 },
    { label: 'Gardiennage', value: 11 },
    { label: 'Nettoyage', value: 12 },
    { label: 'Charges de copropriété', value: 13 },
    { label: 'Frais bancaires', value: 14 },
    { label: 'Travaux d’amélioration', value: 15 },
    { label: 'Frais de notaire', value: 16 },
    { label: 'Frais d’enregistrement', value: 17 },
    { label: 'Frais de publicité', value: 18 },
    { label: 'Transport de matériaux', value: 19 },
    { label: 'Déchets', value: 20 },
    { label: 'Autre', value: 99 }
  ];




  // ============================================================
// INITIALISATION DES GRAPHIQUES DE RENTABILITÉ
// ============================================================

initialiserGraphiquesRentabilite(
  rapport: RapportRentabiliteDto
): void {

  if (!rapport) {
    return;
  }

  const biens = rapport.biens ?? [];
  const synthese = rapport.synthese;

  // ----------------------------------------------------------
  // FORMATAGE DES MONTANTS
  // ----------------------------------------------------------

  const formaterMontant = (montant: number): string => {
    return new Intl.NumberFormat('fr-FR', {
      maximumFractionDigits: 0
    }).format(montant ?? 0) + ' FCFA';
  };

  const optionsMontants = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      },
      tooltip: {
        callbacks: {
          label: (context: any) => {
            return `${context.dataset.label} : ${
              formaterMontant(context.parsed.y ?? context.parsed.x)
            }`;
          }
        }
      }
    }
  };

  // ==========================================================
  // GRAPHIQUE 1 : SYNTHÈSE FINANCIÈRE
  // ==========================================================

  this.rentabiliteSyntheseData = {
    labels: [
      'Loyers encaissés',
      'Charges locatives encaissées',
      'Cautions encaissées',
      'Autres encaissements',
      'Dépenses payées',
      'Dépenses engagées'
    ],
    datasets: [
      {
        label: 'Montant',
        data: [
          synthese.totalLoyersEncaisse,
          synthese.totalChargesLocativesEncaisse,
          synthese.totalCautionsEncaisse,
          synthese.totalAutresEncaissements,
          synthese.totalDepensesPayees,
          synthese.totalDepensesEngagees
        ],
        backgroundColor: [
          '#16a34a',
          '#22c55e',
          '#0d9488',
          '#14b8a6',
          '#ef4444',
          '#f97316'
        ],
        borderRadius: 5
      }
    ]
  };

  this.rentabiliteSyntheseOptions = {
    ...optionsMontants,
    indexAxis: 'y',
    scales: {
      x: {
        beginAtZero: true,
        ticks: {
          callback: (value: number) =>
            new Intl.NumberFormat('fr-FR', {
              notation: 'compact'
            }).format(value)
        }
      }
    }
  };

  // ==========================================================
  // GRAPHIQUE 2 : RÉSULTATS OPÉRATIONNELS PAR BIEN
  // ==========================================================

  this.rentabiliteResultatsData = {
    labels: biens.map(
      bien => `${bien.reference} - ${bien.nom}`
    ),
    datasets: [
      {
        label: 'Résultat de trésorerie',
        data: biens.map(
          bien => bien.resultatOperationnelTresorerie
        ),
        backgroundColor: '#16a34a',
        borderRadius: 5
      },
      {
        label: 'Résultat engagé',
        data: biens.map(
          bien => bien.resultatOperationnelEngage
        ),
        backgroundColor: '#3b82f6',
        borderRadius: 5
      }
    ]
  };

  this.rentabiliteResultatsOptions = {
    ...optionsMontants,
    scales: {
      y: {
        beginAtZero: true
      },
      x: {
        ticks: {
          callback: (value: number) =>
            new Intl.NumberFormat('fr-FR', {
              notation: 'compact'
            }).format(value)
        }
      }
    }
  };

  // ==========================================================
  // GRAPHIQUE 3 : RENDEMENT PAR BIEN
  // ==========================================================

  const biensAvecRendement = biens.filter(
    bien =>
      bien.rendementSurAcquisition !== null ||
      bien.rendementSurValeurEstimee !== null
  );

  this.rentabiliteRendementsData = {
    labels: biensAvecRendement.map(
      bien => `${bien.reference} - ${bien.nom}`
    ),
    datasets: [
      {
        label: 'Rendement sur acquisition',
        data: biensAvecRendement.map(
          bien => bien.rendementSurAcquisition
        ),
        backgroundColor: '#2563eb',
        borderRadius: 5
      },
      {
        label: 'Rendement sur valeur estimée',
        data: biensAvecRendement.map(
          bien => bien.rendementSurValeurEstimee
        ),
        backgroundColor: '#f59e0b',
        borderRadius: 5
      }
    ]
  };

  this.rentabiliteRendementsOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      },
      tooltip: {
        callbacks: {
          label: (context: any) =>
            `${context.dataset.label} : ${context.parsed.y}%`
        }
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: {
          callback: (value: number) => `${value}%`
        }
      }
    }
  };

  // ==========================================================
  // GRAPHIQUE 4 : VENTILATION DES DÉPENSES PAR CATÉGORIE
  // ==========================================================

  const ventilation = new Map<
    number,
    { engage: number; paye: number }
  >();

  biens.forEach(bien => {

    (bien.ventilationCharges ?? []).forEach(charge => {

      const existant = ventilation.get(charge.typeCharge) ?? {
        engage: 0,
        paye: 0
      };

      existant.engage += charge.montantEngage ?? 0;
      existant.paye += charge.montantPaye ?? 0;

      ventilation.set(charge.typeCharge, existant);
    });
  });

  const categories = Array.from(ventilation.entries())
    .sort((a, b) => a[0] - b[0]);

  const labelsCharges = categories.map(([typeCharge]) =>
    this.optionsTypesCharges.find(
      option => option.value === typeCharge
    )?.label ?? `Type ${typeCharge}`
  );

  this.rentabiliteChargesData = {
    labels: labelsCharges,
    datasets: [
      {
        label: 'Dépenses engagées',
        data: categories.map(([, montants]) => montants.engage),
        backgroundColor: '#f97316',
        borderRadius: 5
      },
      {
        label: 'Dépenses payées',
        data: categories.map(([, montants]) => montants.paye),
        backgroundColor: '#16a34a',
        borderRadius: 5
      }
    ]
  };

  this.rentabiliteChargesOptions = {
    ...optionsMontants,
    indexAxis: 'y',
    scales: {
      x: {
        beginAtZero: true,
        ticks: {
          callback: (value: number) =>
            new Intl.NumberFormat('fr-FR', {
              notation: 'compact'
            }).format(value)
        }
      }
    }
  };
}






  // ==========================================================
// RAPPORT OCCUPATION ET VACANCE LOCATIVE
// ==========================================================

bienImmobilierIdOccupationVacance: string | null = null;

rapportOccupationVacance:
  RapportOccupationVacanceDto | null = null;

get biensOccupationVacance(): OccupationBienDto[] {
  return this.rapportOccupationVacance?.biens ?? [];
}

get unitesVacantesOccupation(): UniteVacanteDto[] {
  return this.rapportOccupationVacance?.unitesVacantes ?? [];
}

get nombreUnitesVacantesOccupation(): number {
  return this.rapportOccupationVacance
    ?.synthese.nombreUnitesDisponibles ?? 0;
}


reinitialiserFiltresOccupationVacance(): void {
  this.paramDateDebut = undefined;
  this.paramDateFin = undefined;
  this.bienImmobilierIdOccupationVacance = null;
  this.rapportOccupationVacance = null;
}

initialiserGraphiquesOccupationVacance(
  rapport: RapportOccupationVacanceDto
): void {

  // 1. Répartition des statuts
  this.occupationRepartitionData = {
    labels: rapport.repartitionStatuts.map(x => x.libelle),
    datasets: [{
      data: rapport.repartitionStatuts.map(x => x.nombreUnites),
      hoverOffset: 8
    }]
  };

  this.occupationRepartitionOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      },
      title: {
        display: true,
        text: 'Répartition des unités locatives'
      }
    }
  };

  // 2. Évolution mensuelle
  this.occupationEvolutionData = {
    labels: rapport.evolutionMensuelle.map(x => x.libelleMois),
    datasets: [
      {
        label: 'Taux d’occupation (%)',
        data: rapport.evolutionMensuelle.map(x => x.tauxOccupation),
        tension: 0.3
      },
      {
        label: 'Taux de vacance (%)',
        data: rapport.evolutionMensuelle.map(x => x.tauxVacance),
        tension: 0.3
      }
    ]
  };

  this.occupationEvolutionOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        max: 100,
        ticks: {
          callback: (value: number) => `${value} %`
        }
      }
    }
  };

  // 3. Comparaison des immeubles
  this.occupationBiensData = {
    labels: rapport.biens.map(x => x.nomBien),
    datasets: [{
      label: 'Taux d’occupation (%)',
      data: rapport.biens.map(x => x.tauxOccupation)
    }]
  };

  this.occupationBiensOptions = {
    indexAxis: 'y',
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false
      }
    },
    scales: {
      x: {
        beginAtZero: true,
        max: 100,
        ticks: {
          callback: (value: number) => `${value} %`
        }
      }
    }
  };
}

  /**
   * Dépenses détaillées du rapport.
   */
  get depensesCharges(): DetailChargeBienDto[] {
    return this.rapportCharges?.depenses ?? [];
  }

  // ==========================================================
// CHARGEMENT DES BIENS IMMOBILIERS
// ==========================================================

// ==========================================================
// CHARGEMENT DES BIENS IMMOBILIERS
// ==========================================================

chargerBiens(): void {

  this.biensService.getBiens().subscribe({

    next: (data: BienDto[]) => {

      this.biens = (data ?? []).map(
        (bien: BienDto) => ({
          label: `${bien.reference} - ${bien.nom}`,
          value: bien.id
        })
      );

      console.log('Biens chargés :', this.biens);

      // Forcer la mise à jour de la vue Angular.
      this.cdr.detectChanges();
    },

    error: (err: unknown) => {

      console.error(
        'Erreur chargement des biens immobiliers :',
        err
      );

      this.biens = [];

      this.messageService.add({
        severity: 'error',
        summary: 'Erreur',
        detail:
          'Impossible de charger la liste des biens immobiliers.'
      });

      this.cdr.detectChanges();
    }
  });
}

getTypeUniteLibelle(type: TypeUniteLocative | number): string {
  switch (type) {
    case TypeUniteLocative.Appartement:
      return 'Appartement';

    case TypeUniteLocative.Maison:
      return 'Maison';

    case TypeUniteLocative.Villa:
      return 'Villa';

    case TypeUniteLocative.Boutique:
      return 'Boutique';

    case TypeUniteLocative.Terrain:
      return 'Terrain';

    case TypeUniteLocative.Chambre:
      return 'Chambre';

    case TypeUniteLocative.Studio:
      return 'Studio';

    case TypeUniteLocative.Magasin:
      return 'Magasin';

    case TypeUniteLocative.Bureau:
      return 'Bureau';

    case TypeUniteLocative.Duplex:
      return 'Duplex';

    case TypeUniteLocative.Bungalow:
      return 'Bungalow';

    case TypeUniteLocative.Penthouse:
      return 'Penthouse';

    case TypeUniteLocative.Entrepot:
      return 'Entrepôt';

    case TypeUniteLocative.Parking:
      return 'Parking';

    case TypeUniteLocative.Cave:
      return 'Cave';

    default:
      return 'Non défini';
  }
}

  /**
   * Réinitialisation des filtres.
   */
  reinitialiserFiltresCharges(): void {

    this.dateDebutCharges = undefined;
    this.dateFinCharges = undefined;

    this.bienImmobilierIdCharges = null;

    this.typeChargeSelectionne = null;

    this.statutPaiementCharges = 'Tous';
  }

  // ==========================================================
  // CONTRATS : DONNÉES ET INDICATEURS
  // ==========================================================

  /**
   * Données brutes du rapport des contrats.
   */
  get contrats(): RapportContratDto[] {
    return (this.donneesRapport ?? []) as RapportContratDto[];
  }

  /**
   * Nombre total de contrats.
   */
  get nombreTotalContrats(): number {
    return this.contrats.length;
  }

  /**
   * Contrats officiellement en attente.
   */
  get nombreContratsEnAttente(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'EnAttente'
    ).length;
  }

  /**
   * Contrats actifs dont la date de fin n'est pas dépassée.
   */
  get nombreContratsActifs(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire
    ).length;
  }

  /**
   * Contrats encore marqués Actif,
   * mais dont la date de fin est dépassée.
   */
  get nombreContratsEcheanceDepassee(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        c.estExpire
    ).length;
  }

  /**
   * Contrats dont le statut officiel est Expire.
   */
  get nombreContratsExpires(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'Expire'
    ).length;
  }

  /**
   * Contrats officiellement résiliés.
   */
  get nombreContratsResilies(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Resilie' ||
        c.estResilie
    ).length;
  }

  /**
   * Contrats arrivant à échéance dans les 30 jours.
   */
  get nombreEcheances30Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 0 &&
        c.joursAvantExpiration <= 30
    ).length;
  }

  /**
   * Contrats arrivant à échéance entre 31 et 60 jours.
   */
  get nombreEcheances60Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 31 &&
        c.joursAvantExpiration <= 60
    ).length;
  }

  /**
   * Contrats arrivant à échéance entre 61 et 90 jours.
   */
  get nombreEcheances90Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 61 &&
        c.joursAvantExpiration <= 90
    ).length;
  }

  /**
   * Contrats actifs dont l'échéance est dans les 90 jours.
   */
  get nombreEcheances90JoursTotal(): number {
    return (
      this.nombreEcheances30Jours +
      this.nombreEcheances60Jours +
      this.nombreEcheances90Jours
    );
  }

  // ==========================================================
  // CONTRATS : APPLICATION DES FILTRES
  // ==========================================================

  /**
   * Retourne les contrats correspondant aux filtres sélectionnés.
   *
   * Les filtres sont appliqués côté Angular.
   * Les données originales restent intactes.
   */

get contratsFiltres(): RapportContratDto[] {

  let resultat = [...this.contrats];

  // FILTRE PAR STATUT

  if (
    this.statutContratSelectionne &&
    this.statutContratSelectionne !== 'Tous'
  ) {
    resultat = resultat.filter(
      c => c.statutContrat === this.statutContratSelectionne
    );
  }

  // FILTRE PAR ÉCHÉANCE

  switch (this.echeanceContratSelectionnee) {

    case '30':
      resultat = resultat.filter(
        c =>
          c.statutContrat === 'Actif' &&
          !c.estExpire &&
          c.joursAvantExpiration >= 0 &&
          c.joursAvantExpiration <= 30
      );
      break;

    case '60':
      resultat = resultat.filter(
        c =>
          c.statutContrat === 'Actif' &&
          !c.estExpire &&
          c.joursAvantExpiration >= 31 &&
          c.joursAvantExpiration <= 60
      );
      break;

    case '90':
      resultat = resultat.filter(
        c =>
          c.statutContrat === 'Actif' &&
          !c.estExpire &&
          c.joursAvantExpiration >= 61 &&
          c.joursAvantExpiration <= 90
      );
      break;

    case 'Depassee':
      resultat = resultat.filter(
        c =>
          c.statutContrat === 'Actif' &&
          c.estExpire
      );
      break;

    case 'Plus90':
      resultat = resultat.filter(
        c =>
          c.statutContrat === 'Actif' &&
          !c.estExpire &&
          c.joursAvantExpiration > 90
      );
      break;
  }

  return resultat;
}

  /**
   * Réinitialise les filtres du rapport des contrats.
   */
  reinitialiserFiltresContrats(): void {

    this.statutContratSelectionne = 'Tous';

    this.echeanceContratSelectionnee = 'Toutes';
  }

  /**
   * Indique si au moins un filtre est actif.
   */
  get filtresContratsActifs(): boolean {

    return (
      this.statutContratSelectionne !== 'Tous' ||
      this.echeanceContratSelectionnee !== 'Toutes'
    );
  }

  // ==========================================================
  // INITIALISATION
  // ==========================================================

ngOnInit(): void {
  this.chargerLocataires();
  this.chargerBiens();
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

        this.reinitialiserFiltresContrats();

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
      // CHARGES ET DÉPENSES IMMOBILIÈRES
      // --------------------------------------------------------

      case 'charges-biens':

        this.titreModalParametres =
          'Filtres du rapport des charges et dépenses';

        this.rapportCibleParametres =
          'charges-biens';

        this.reinitialiserFiltresCharges();

        this.displayModalParametres = true;

        break;

        // --------------------------------------------------------
        // OCCUPATION ET VACANCE LOCATIVE
        // --------------------------------------------------------

        case 'occupation-vacance':

          this.titreModalParametres =
            'Paramètres du rapport d’occupation et de vacance';

          this.rapportCibleParametres =
            'occupation-vacance';

          this.reinitialiserFiltresOccupationVacance();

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
            this.initialiserGraphiquesRentabilite(data);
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
          detail:
            'Veuillez sélectionner la date du rapport.'
        });

        return;
      }

      const dateRegex = /^\d{4}-\d{2}-\d{2}$/;

      if (!dateRegex.test(this.paramDateRapport)) {

        this.messageService.add({
          severity: 'warn',
          summary: 'Format invalide',
          detail:
            'La date doit être au format AAAA-MM-JJ.'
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

        // ========================================================
    // 5. CHARGES ET DÉPENSES IMMOBILIÈRES
    // ========================================================

    if (
      this.rapportCibleParametres === 'charges-biens'
    ) {

      // Les dates sont facultatives, mais doivent être cohérentes.

      const dateRegex = /^\d{4}-\d{2}-\d{2}$/;

      if (
        this.dateDebutCharges &&
        !dateRegex.test(this.dateDebutCharges)
      ) {
        this.messageService.add({
          severity: 'warn',
          summary: 'Date invalide',
          detail: 'La date de début doit être au format AAAA-MM-JJ.'
        });
        return;
      }

      if (
        this.dateFinCharges &&
        !dateRegex.test(this.dateFinCharges)
      ) {
        this.messageService.add({
          severity: 'warn',
          summary: 'Date invalide',
          detail: 'La date de fin doit être au format AAAA-MM-JJ.'
        });
        return;
      }

      if (
        this.dateDebutCharges &&
        this.dateFinCharges &&
        this.dateDebutCharges > this.dateFinCharges
      ) {
        this.messageService.add({
          severity: 'warn',
          summary: 'Dates incohérentes',
          detail: 'La date de début ne peut pas dépasser la date de fin.'
        });
        return;
      }

      this.displayModalParametres = false;

      this.chargerRapportChargesBiens();

      return;
    }

    // ========================================================
    // 6. OCCUPATION ET VACANCE LOCATIVE
    // ========================================================

    if (
      this.rapportCibleParametres === 'occupation-vacance'
    ) {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;

      this.chargerRapportOccupationVacance();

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

          this.cdr.detectChanges();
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

          this.cdr.detectChanges();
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
  // RAPPORT DES CHARGES ET DÉPENSES IMMOBILIÈRES
  // ==========================================================

  chargerRapportChargesBiens(): void {

    this.isLoading.set(true);

    this.rapportsService
      .getRapportChargesBiens(
        this.dateDebutCharges,
        this.dateFinCharges,
        this.bienImmobilierIdCharges ?? undefined,
        this.typeChargeSelectionne ?? undefined,
        this.statutPaiementCharges
      )
      .subscribe({

        next: (data) => {

          this.rapportCharges = data;

          this.donneesBrutesGlobales = data;

          this.donneesRapport =
            data?.depenses ?? [];

          this.rapportActifTitre =
            'Rapport des charges et dépenses immobilières';

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Rapport généré',
            detail:
              'Le rapport des charges et dépenses a été chargé avec succès.'
          });

          this.cdr.detectChanges();
        },

        error: (err: unknown) => {

          console.error(
            'Erreur rapport charges et dépenses :',
            err
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de charger le rapport des charges et dépenses.'
          });

          this.cdr.detectChanges();
        }
      });
  }

  // ==========================================================
// RAPPORT OCCUPATION ET VACANCE LOCATIVE
// ==========================================================

chargerRapportOccupationVacance(): void {

  if (!this.paramDateDebut || !this.paramDateFin) {
    return;
  }

  this.isLoading.set(true);

  this.rapportsService
    .getRapportOccupationVacance(
      this.paramDateDebut,
      this.paramDateFin,
      this.bienImmobilierIdOccupationVacance ?? undefined
    )
    .subscribe({

      next: (data: RapportOccupationVacanceDto) => {

        this.rapportOccupationVacance = data;
        this.initialiserGraphiquesOccupationVacance(data);
        this.donneesBrutesGlobales = data;

        this.donneesRapport =
          data?.biens ?? [];

        this.rapportActifTitre =
          'Rapport d’occupation et de vacance locative';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail:
            'Le rapport d’occupation et de vacance locative a été chargé avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur rapport occupation et vacance :',
          err
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de charger le rapport d’occupation et de vacance locative.'
        });

        this.cdr.detectChanges();
      }
    });
}

  // ==========================================================
  // EXPORT PDF
  // ==========================================================


private getLibelleStatutContratPdf(): string {

  switch (this.statutContratSelectionne) {

    case 'EnAttente':
      return 'En attente';

    case 'Actif':
      return 'Actifs';

    case 'Expire':
      return 'Expirés';

    case 'Resilie':
      return 'Résiliés';

    case 'Tous':
    default:
      return 'Tous les statuts';
  }
}


private getLibelleEcheanceContratPdf(): string {

  switch (this.echeanceContratSelectionnee) {

    case '30':
      return 'Dans les 30 prochains jours';

    case '60':
      return 'Dans les 31 à 60 prochains jours';

    case '90':
      return 'Dans les 61 à 90 prochains jours';

    case 'Depassee':
      return 'Échéance dépassée';

    case 'Plus90':
      return 'Au-delà de 90 jours';

    case 'SansEcheance':
      return 'Sans échéance à venir';

    case 'Toutes':
    default:
      return 'Toutes les échéances';
  }
}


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

    // Pour le rapport des contrats, le PDF utilise
    // les données correspondant aux filtres sélectionnés.

const contratsSelectionnes = this.contratsFiltres;

const payload =
  this.typeRapportActif === 'contrats'
    ? {
        criteres: {
          statut: this.getLibelleStatutContratPdf(),
          echeance: this.getLibelleEcheanceContratPdf()
        },
        contrats: contratsSelectionnes
      }
    : (
        this.donneesBrutesGlobales ??
        this.donneesRapport
      );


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
