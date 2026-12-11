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
  RapportRentabiliteDto,
  RapportEncaissementRecouvrementDto,
} from '../services/rapports.service';

import { UtilisateursService } from '../services/utilisateurs.service';
import { BiensService } from '../services/biens.service';
import { AuthService } from '../login/auth.service';

// ============================================================
// MODELS
// ============================================================

import {
  UtilisateurDto,
  RoleUtilisateur,
  BienDto,
  TypeUniteLocative
} from '../models/gestimmo.models';

import {
  RapportMaintenanceDto
} from '../models/rapport-maintenance.model';

import {
  RapportPatrimoineDto
} from '../models/rapport-patrimoine.model';

import { RapportResultatFiscalDto } from '../models/rapport-resultat-fiscal.model';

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

  providers: [MessageService],

  templateUrl: './rapports.html',
  styleUrls: ['./rapports.scss']
})
export class Rapports implements OnInit {

  // ==========================================================
  // SERVICES
  // ==========================================================

  private readonly biensService = inject(BiensService);
  private readonly rapportsService = inject(RapportsService);
  private readonly messageService = inject(MessageService);
  private readonly utilisateurService = inject(UtilisateursService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly authService = inject(AuthService);

  // ==========================================================
  // ÉTAT GÉNÉRAL
  // ==========================================================

  readonly isLoading = signal<boolean>(false);
  readonly Math = Math;

  rapportActifTitre = '';
  typeRapportActif = '';

  statutContratSelectionne = 'Tous';
  echeanceContratSelectionnee = 'Toutes';

  donneesRapport: any[] = [];
  donneesBrutesGlobales: any = null;

  // ==========================================================
  // LOCATAIRES
  // ==========================================================

  locataires: { label: string; value: string }[] = [];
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
  paramDateRapport?: string;


  // ==========================================================
  // GRAPHIQUES — OCCUPATION ET VACANCE
  // ==========================================================

  occupationRepartitionData: any;
  occupationRepartitionOptions: any;

  occupationEvolutionData: any;
  occupationEvolutionOptions: any;

  occupationBiensData: any;
  occupationBiensOptions: any;

  // ==========================================================
  // GRAPHIQUES — RENTABILITÉ
  // ==========================================================

  rentabiliteSyntheseData: any;
  rentabiliteSyntheseOptions: any;

  rentabiliteResultatsData: any;
  rentabiliteResultatsOptions: any;

  rentabiliteRendementsData: any;
  rentabiliteRendementsOptions: any;

  rentabiliteChargesData: any;
  rentabiliteChargesOptions: any;

  // ==========================================================
  // GRAPHIQUES — ENCAISSEMENT ET RECOUVREMENT
  // ==========================================================

  rapportRecouvrement: RapportEncaissementRecouvrementDto | null = null;

  recouvrementStatutsData: any;
  recouvrementStatutsOptions: any;

  recouvrementEvolutionData: any;
  recouvrementEvolutionOptions: any;

  recouvrementBiensData: any;
  recouvrementBiensOptions: any;

  // Dates réellement utilisées pour générer le rapport.
  // Elles sont conservées indépendamment des champs de la modale.
  private recouvrementDateDebut: string | null = null;
  private recouvrementDateFin: string | null = null;

  // ==========================================================
// RAPPORT DE MAINTENANCE
// ==========================================================

  rapportMaintenance: RapportMaintenanceDto | null = null;

  // Graphique : répartition par catégorie
  maintenanceCategoriesData: any;
  maintenanceCategoriesOptions: any;

  // Graphique : répartition par priorité
  maintenancePrioritesData: any;
  maintenancePrioritesOptions: any;

  // Graphique : répartition par statut
  maintenanceStatutsData: any;
  maintenanceStatutsOptions: any;

  // Graphique : évolution mensuelle
  maintenanceEvolutionData: any;
  maintenanceEvolutionOptions: any;

  // Graphique : incidents par bien
  maintenanceBiensData: any;
  maintenanceBiensOptions: any;

  // Dates réellement utilisées
  private maintenanceDateDebut: string | null = null;
  private maintenanceDateFin: string | null = null;

  // ==========================================================
// RAPPORT DU PATRIMOINE IMMOBILIER
// ==========================================================

  rapportPatrimoine: RapportPatrimoineDto | null = null;
  // ==========================================================
  // FILTRES DU RAPPORT DES CONTRATS
  // ==========================================================


  // ============================================================
  // GRAPHIQUES DU RAPPORT PATRIMOINE
  // ============================================================

  patrimoineStatutsData: any = {};
  patrimoineStatutsOptions: any = {};

  patrimoineOccupationData: any = {};
  patrimoineOccupationOptions: any = {};

  patrimoineLoyersData: any = {};
  patrimoineLoyersOptions: any = {};

  patrimoineChargesData: any = {};
  patrimoineChargesOptions: any = {};

  rapportResultatFiscal: RapportResultatFiscalDto | null = null;
  private resultatFiscalDateDebut: string | null = null;
  private resultatFiscalDateFin: string | null = null;
  // ==========================================================
  // GRAPHIQUES — RÉSULTAT FISCAL
  // ==========================================================

  // Comparaison de la fiscalité entre les deux scénarios.
  resultatFiscalComparaisonData: any = null;
  resultatFiscalComparaisonOptions: any = null;

  // Composition des impôts pour chaque scénario.
  resultatFiscalCompositionData: any = null;
  resultatFiscalCompositionOptions: any = null;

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
    { label: 'Au-delà de 90 jours', value: 'Plus90' }
  ];

  // ==========================================================
  // FILTRES DU RAPPORT DES CHARGES
  // ==========================================================

  dateDebutCharges?: string;
  dateFinCharges?: string;

  bienImmobilierIdCharges: string | null = null;

  biens: { label: string; value: string }[] = [];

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

  // ==========================================================
  // RAPPORT OCCUPATION ET VACANCE LOCATIVE
  // ==========================================================

  bienImmobilierIdOccupationVacance: string | null = null;

  rapportOccupationVacance: RapportOccupationVacanceDto | null = null;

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

  get depensesCharges(): DetailChargeBienDto[] {
    return this.rapportCharges?.depenses ?? [];
  }

  // ==========================================================
  // INITIALISATION
  // ==========================================================

  ngOnInit(): void {
    this.chargerLocataires();
    this.chargerBiens();
  }

  // ==========================================================
  // GRAPHIQUES DE RENTABILITÉ
  // ==========================================================

  initialiserGraphiquesRentabilite(
    rapport: RapportRentabiliteDto
  ): void {

    if (!rapport) {
      return;
    }

    const biens = rapport.biens ?? [];
    const synthese = rapport.synthese;

    const formaterMontant = (montant: number): string =>
      new Intl.NumberFormat('fr-FR', {
        maximumFractionDigits: 0
      }).format(montant ?? 0) + ' FCFA';

    const optionsMontants = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { position: 'bottom' },
        tooltip: {
          callbacks: {
            label: (context: any) =>
              `${context.dataset.label} : ${
                formaterMontant(context.parsed.y ?? context.parsed.x)
              }`
          }
        }
      }
    };

    // 1. Synthèse financière

    this.rentabiliteSyntheseData = {
      labels: [
        'Loyers encaissés',
        'Charges locatives encaissées',
        'Cautions encaissées',
        'Autres encaissements',
        'Dépenses payées',
        'Dépenses engagées'
      ],
      datasets: [{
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
      }]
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

    // 2. Résultats opérationnels par bien

    this.rentabiliteResultatsData = {
      labels: biens.map(
        bien => `${bien.reference ?? ''} - ${bien.nom ?? ''}`
      ),
      datasets: [
        {
          label: 'Résultat de trésorerie',
          data: biens.map(bien => bien.resultatOperationnelTresorerie),
          backgroundColor: '#16a34a',
          borderRadius: 5
        },
        {
          label: 'Résultat engagé',
          data: biens.map(bien => bien.resultatOperationnelEngage),
          backgroundColor: '#3b82f6',
          borderRadius: 5
        }
      ]
    };

    this.rentabiliteResultatsOptions = {
      ...optionsMontants,
      scales: {
        y: { beginAtZero: true },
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

    // 3. Rendements par bien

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
        legend: { position: 'bottom' },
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

    // 4. Ventilation des dépenses par catégorie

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
// GRAPHIQUES — RÉSULTAT FISCAL
// ==========================================================

initialiserGraphiquesResultatFiscal(
  rapport: RapportResultatFiscalDto
): void {

  if (!rapport?.scenarioForfait30 || !rapport?.scenarioFraisReels) {
    return;
  }

  const forfait = rapport.scenarioForfait30;
  const fraisReels = rapport.scenarioFraisReels;

  const formaterMontant = (montant: number): string =>
    new Intl.NumberFormat('fr-FR', {
      maximumFractionDigits: 0
    }).format(montant ?? 0) + ' FCFA';

  // ========================================================
  // 1. COMPARAISON DE LA FISCALITÉ
  // ========================================================

  this.resultatFiscalComparaisonData = {
    labels: [
      'Forfait 30 %',
      'Frais réels'
    ],
    datasets: [
      {
        label: 'Total des impôts',
        data: [
          forfait.totalFiscalite,
          fraisReels.totalFiscalite
        ],
        backgroundColor: [
          '#2563EB',
          '#16A34A'
        ],
        borderRadius: 6
      },
      {
        label: 'Résultat après fiscalité',
        data: [
          forfait.resultatApresFiscalite,
          fraisReels.resultatApresFiscalite
        ],
        backgroundColor: [
          '#93C5FD',
          '#86EFAC'
        ],
        borderRadius: 6
      }
    ]
  };

  this.resultatFiscalComparaisonOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      },
      tooltip: {
        callbacks: {
          label: (context: any) =>
            `${context.dataset.label} : ${
              formaterMontant(context.parsed.y ?? 0)
            }`
        }
      }
    },
    scales: {
      y: {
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

  // ========================================================
  // 2. COMPOSITION DE LA FISCALITÉ
  // ========================================================

  this.resultatFiscalCompositionData = {
    labels: [
      'Forfait 30 %',
      'Frais réels'
    ],
    datasets: [
      {
        label: 'Impôt principal sur les revenus fonciers',
        data: [
          forfait.montantImpotPrincipal,
          fraisReels.montantImpotPrincipal
        ],
        backgroundColor: '#2563EB',
        borderRadius: 4
      },
      {
        label: 'Centimes additionnels communaux (CAC)',
        data: [
          forfait.montantCac,
          fraisReels.montantCac
        ],
        backgroundColor: '#F59E0B',
        borderRadius: 4
      },
      {
        label: 'Impôt sur la propriété foncière',
        data: [
          forfait.montantImpotProprieteFonciere,
          fraisReels.montantImpotProprieteFonciere
        ],
        backgroundColor: '#16A34A',
        borderRadius: 4
      },
      {
        label: 'Autres impôts',
        data: [
          forfait.montantAutresImpots,
          fraisReels.montantAutresImpots
        ],
        backgroundColor: '#9333EA',
        borderRadius: 4
      }
    ]
  };

  this.resultatFiscalCompositionOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      },
      tooltip: {
        callbacks: {
          label: (context: any) =>
            `${context.dataset.label} : ${
              formaterMontant(context.parsed.y ?? 0)
            }`
        }
      }
    },
    scales: {
      x: {
        stacked: true
      },
      y: {
        stacked: true,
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
  // GRAPHIQUES OCCUPATION ET VACANCE
  // ==========================================================

  initialiserGraphiquesOccupationVacance(
    rapport: RapportOccupationVacanceDto
  ): void {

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
        legend: { position: 'bottom' },
        title: {
          display: true,
          text: 'Répartition des unités locatives'
        }
      }
    };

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
        legend: { position: 'bottom' }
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
        legend: { display: false }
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

  // ==========================================================
  // GRAPHIQUES ENCAISSEMENT ET RECOUVREMENT
  // ==========================================================

  initialiserGraphiquesRecouvrement(
    rapport: RapportEncaissementRecouvrementDto
  ): void {

    if (!rapport?.synthese) {
      return;
    }

    const synthese = rapport.synthese;
    const evolution = rapport.evolutionMensuelle ?? [];
    const biens = rapport.biens ?? [];

    const formaterMontant = (montant: number): string =>
      new Intl.NumberFormat('fr-FR', {
        maximumFractionDigits: 0
      }).format(montant ?? 0) + ' FCFA';

    // 1. Répartition des échéances

    this.recouvrementStatutsData = {
      labels: [
        'Réglées',
        'Partiellement réglées',
        'Impayées'
      ],
      datasets: [{
        data: [
          synthese.nombreEcheancesReglees ?? 0,
          synthese.nombreEcheancesPartiellementReglees ?? 0,
          synthese.nombreEcheancesImpayees ?? 0
        ],
        backgroundColor: [
          '#16a34a',
          '#f59e0b',
          '#ef4444'
        ],
        hoverOffset: 8
      }]
    };

    this.recouvrementStatutsOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { position: 'bottom' },
        tooltip: {
          callbacks: {
            label: (context: any) =>
              `${context.label} : ${context.parsed ?? 0} échéance(s)`
          }
        }
      }
    };

    // 2. Évolution mensuelle des montants

    this.recouvrementEvolutionData = {
      labels: evolution.map(x => x.libelle),
      datasets: [
        {
          label: 'Montant exigible',
         data: evolution.map(x => x.totalExigible ?? 0),
          backgroundColor: '#3b82f6',
          borderColor: '#3b82f6',
          borderWidth: 2,
          borderRadius: 5
        },
        {
          label: 'Montant encaissé',
          data: evolution.map(x => x.totalEncaisse),
          backgroundColor: '#16a34a',
          borderColor: '#16a34a',
          borderWidth: 2,
          borderRadius: 5
        }
      ]
    };

    this.recouvrementEvolutionOptions = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { position: 'bottom' },
        tooltip: {
          callbacks: {
            label: (context: any) =>
              `${context.dataset.label} : ${
                formaterMontant(context.parsed.y ?? 0)
              }`
          }
        }
      },
      scales: {
        y: {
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

    // 3. Taux de recouvrement par bien

    this.recouvrementBiensData = {
      labels: biens.map(
        bien => `${bien.referenceBien} - ${bien.nomBien}`
      ),
      datasets: [{
        label: 'Taux de recouvrement',
        data: biens.map(bien => bien.tauxRecouvrement),
        backgroundColor: '#0d9488',
        borderRadius: 5
      }]
    };

    this.recouvrementBiensOptions = {
      indexAxis: 'y',
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: { display: false },
        tooltip: {
          callbacks: {
            label: (context: any) =>
              `Recouvrement : ${context.parsed.x ?? 0} %`
          }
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

  initialiserGraphiquesMaintenance(
  rapport: RapportMaintenanceDto
): void {

  if (!rapport?.synthese) {
    return;
  }

  const categories = rapport.repartitionCategories ?? [];
  const priorites = rapport.repartitionPriorites ?? [];
  const statuts = rapport.repartitionStatuts ?? [];
  const evolution = rapport.evolutionMensuelle ?? [];
  const biens = rapport.incidentsParBien ?? [];

  // 1. Répartition par catégorie

  this.maintenanceCategoriesData = {
    labels: categories.map(x => x.categorie),
    datasets: [{
      data: categories.map(x => x.nombreIncidents),
      hoverOffset: 8
    }]
  };

  this.maintenanceCategoriesOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom' },
      title: {
        display: true,
        text: 'Incidents par catégorie'
      }
    }
  };

  // 2. Répartition par priorité

  this.maintenancePrioritesData = {
    labels: priorites.map(x => x.priorite),
    datasets: [{
      label: 'Nombre d’incidents',
      data: priorites.map(x => x.nombreIncidents),
      borderRadius: 5
    }]
  };

  this.maintenancePrioritesOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { display: false },
      title: {
        display: true,
        text: 'Incidents par priorité'
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: { precision: 0 }
      }
    }
  };

  // 3. Répartition par statut

  this.maintenanceStatutsData = {
    labels: statuts.map(x => x.statut),
    datasets: [{
      data: statuts.map(x => x.nombreIncidents),
      hoverOffset: 8
    }]
  };

  this.maintenanceStatutsOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom' },
      title: {
        display: true,
        text: 'État des incidents'
      }
    }
  };

  // 4. Évolution mensuelle

  this.maintenanceEvolutionData = {
    labels: evolution.map(x => x.libelleMois),
    datasets: [
      {
        label: 'Incidents déclarés',
        data: evolution.map(x => x.nombreIncidents),
        borderColor: '#3b82f6',
        backgroundColor: '#3b82f6',
        tension: 0.3
      },
      {
        label: 'Incidents résolus ou clôturés',
        data: evolution.map(x => x.nombreResolus),
        borderColor: '#16a34a',
        backgroundColor: '#16a34a',
        tension: 0.3
      }
    ]
  };

  this.maintenanceEvolutionOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom' },
      title: {
        display: true,
        text: 'Évolution mensuelle des incidents'
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: { precision: 0 }
      }
    }
  };

  // 5. Incidents par bien immobilier

  this.maintenanceBiensData = {
    labels: biens.map(x => x.nomBien),
    datasets: [
      {
        label: 'Incidents',
        data: biens.map(x => x.nombreIncidents),
        backgroundColor: '#3b82f6',
        borderRadius: 5
      },
      {
        label: 'Résolus ou clôturés',
        data: biens.map(x => x.nombreResolus),
        backgroundColor: '#16a34a',
        borderRadius: 5
      },
      {
        label: 'En cours',
        data: biens.map(x => x.nombreEnCours),
        backgroundColor: '#f59e0b',
        borderRadius: 5
      }
    ]
  };

  this.maintenanceBiensOptions = {
    indexAxis: 'y',
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: { position: 'bottom' },
      title: {
        display: true,
        text: 'Incidents par bien immobilier'
      }
    },
    scales: {
      x: {
        beginAtZero: true,
        ticks: { precision: 0 }
      }
    }
  };
  }


initialiserGraphiquesPatrimoine(
  rapport: RapportPatrimoineDto
): void {

  if (!rapport?.synthese) {
    return;
  }

  const synthese = rapport.synthese;
  const biens = rapport.biens ?? [];

  // ============================================================
  // 1. RÉPARTITION DES UNITÉS PAR STATUT
  // ============================================================

  this.patrimoineStatutsData = {
    labels: [
      'Louées',
      'Disponibles',
      'Réservées',
      'En travaux'
    ],
    datasets: [
      {
        data: [
          synthese.nombreLouees,
          synthese.nombreDisponibles,
          synthese.nombreReservees,
          synthese.nombreEnTravaux
        ],
        backgroundColor: [
          '#16A34A',
          '#2563EB',
          '#F59E0B',
          '#DC2626'
        ],
        hoverBackgroundColor: [
          '#15803D',
          '#1D4ED8',
          '#D97706',
          '#B91C1C'
        ]
      }
    ]
  };

  this.patrimoineStatutsOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        position: 'bottom'
      }
    }
  };

  // ============================================================
  // 2. TAUX D'OCCUPATION PAR BIEN
  // ============================================================

  this.patrimoineOccupationData = {
    labels: biens.map(bien =>
      bien.nom || bien.reference
    ),
    datasets: [
      {
        label: 'Taux d’occupation (%)',
        data: biens.map(bien =>
          bien.tauxOccupation
        ),
        backgroundColor: '#2563EB',
        borderRadius: 6
      }
    ]
  };

  this.patrimoineOccupationOptions = {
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
          callback: (value: string | number) => `${value} %`
        }
      }
    }
  };

  // ============================================================
  // 3. COMPARAISON DES LOYERS MENSUELS
  // ============================================================

  this.patrimoineLoyersData = {
    labels: [
      'Loyers mensuels actuels',
      'Loyers mensuels potentiels'
    ],
    datasets: [
      {
        label: 'Montant (FCFA)',
        data: [
          synthese.totalLoyersMensuels,
          synthese.totalLoyersPotentiels
        ],
        backgroundColor: [
          '#16A34A',
          '#2563EB'
        ],
        borderRadius: 6
      }
    ]
  };

  this.patrimoineLoyersOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: {
          callback: (value: string | number) =>
            Number(value).toLocaleString('fr-FR')
        }
      }
    }
  };

  // ============================================================
  // 4. COMPARAISON DES CHARGES MENSUELLES
  // ============================================================

  this.patrimoineChargesData = {
    labels: [
      'Charges mensuelles actuelles',
      'Charges mensuelles potentielles'
    ],
    datasets: [
      {
        label: 'Montant (FCFA)',
        data: [
          synthese.totalChargesMensuelles,
          synthese.totalChargesPotentielles
        ],
        backgroundColor: [
          '#F59E0B',
          '#7C3AED'
        ],
        borderRadius: 6
      }
    ]
  };

  this.patrimoineChargesOptions = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: {
      legend: {
        display: false
      }
    },
    scales: {
      y: {
        beginAtZero: true,
        ticks: {
          callback: (value: string | number) =>
            Number(value).toLocaleString('fr-FR')
        }
      }
    }
  };
}

  // ==========================================================
  // CHARGEMENT DES BIENS
  // ==========================================================

  chargerBiens(): void {

    this.biensService.getBiens().subscribe({

      next: (data: BienDto[]) => {
        this.biens = (data ?? []).map((bien: BienDto) => ({
          label: `${bien.reference} - ${bien.nom}`,
          value: bien.id
        }));

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {
        console.error('Erreur chargement des biens immobiliers :', err);

        this.biens = [];

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger la liste des biens immobiliers.'
        });

        this.cdr.detectChanges();
      }
    });
  }

  chargerRapportResultatFiscal(
  societeId: string,
  dateDebut: string,
  dateFin: string
): void {

  this.resultatFiscalDateDebut = dateDebut;
  this.resultatFiscalDateFin = dateFin;
  this.isLoading.set(true);
  this.rapportResultatFiscal = null;
  this.donneesRapport = [];
  this.donneesBrutesGlobales = null;

  this.rapportsService
    .getRapportResultatFiscal(societeId, dateDebut, dateFin)
    .subscribe({

      next: (rapport: RapportResultatFiscalDto) => {

      this.rapportResultatFiscal = rapport;
      this.donneesBrutesGlobales = rapport;

      // Initialisation des graphiques fiscaux.
      this.initialiserGraphiquesResultatFiscal(rapport);

        this.rapportActifTitre =
          'Rapport du résultat immobilier après fiscalité';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail: 'Le rapport fiscal a été chargé avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur lors du chargement du rapport fiscal :',
          err
        );

        this.rapportResultatFiscal = null;
        this.donneesBrutesGlobales = null;
        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger le rapport fiscal.'
        });

        this.cdr.detectChanges();
      }
    });
}

  // ==========================================================
  // LIBELLÉ DU TYPE D'UNITÉ
  // ==========================================================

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

  // ==========================================================
  // FILTRES DES CHARGES
  // ==========================================================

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

  get contrats(): RapportContratDto[] {
    return (this.donneesRapport ?? []) as RapportContratDto[];
  }

  get nombreTotalContrats(): number {
    return this.contrats.length;
  }

  get nombreContratsEnAttente(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'EnAttente'
    ).length;
  }

  get nombreContratsActifs(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'Actif' && !c.estExpire
    ).length;
  }

  get nombreContratsEcheanceDepassee(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'Actif' && c.estExpire
    ).length;
  }

  get nombreContratsExpires(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'Expire'
    ).length;
  }

  get nombreContratsResilies(): number {
    return this.contrats.filter(
      c => c.statutContrat === 'Resilie' || c.estResilie
    ).length;
  }

  get nombreEcheances30Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 0 &&
        c.joursAvantExpiration <= 30
    ).length;
  }

  get nombreEcheances60Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 31 &&
        c.joursAvantExpiration <= 60
    ).length;
  }

  get nombreEcheances90Jours(): number {
    return this.contrats.filter(
      c =>
        c.statutContrat === 'Actif' &&
        !c.estExpire &&
        c.joursAvantExpiration >= 61 &&
        c.joursAvantExpiration <= 90
    ).length;
  }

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

  get contratsFiltres(): RapportContratDto[] {

    let resultat = [...this.contrats];

    if (
      this.statutContratSelectionne &&
      this.statutContratSelectionne !== 'Tous'
    ) {
      resultat = resultat.filter(
        c => c.statutContrat === this.statutContratSelectionne
      );
    }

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
          c => c.statutContrat === 'Actif' && c.estExpire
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

  reinitialiserFiltresContrats(): void {
    this.statutContratSelectionne = 'Tous';
    this.echeanceContratSelectionnee = 'Toutes';
  }

  get filtresContratsActifs(): boolean {
    return (
      this.statutContratSelectionne !== 'Tous' ||
      this.echeanceContratSelectionnee !== 'Toutes'
    );
  }

  // ==========================================================
  // RÉINITIALISATION OCCUPATION ET VACANCE
  // ==========================================================

  reinitialiserFiltresOccupationVacance(): void {
    this.paramDateDebut = undefined;
    this.paramDateFin = undefined;
    this.bienImmobilierIdOccupationVacance = null;
    this.rapportOccupationVacance = null;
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
          .map((u: UtilisateurDto) => ({
            label: `${u.prenom} ${u.nom} (${u.email})`,
            value: u.id
          }));

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {
        console.error('Erreur chargement locataires :', err);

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

  get locatairesFiltres(): { label: string; value: string }[] {

    if (
      !this.filtreLocataire ||
      this.filtreLocataire.trim() === ''
    ) {
      return this.locataires;
    }

    const recherche = this.filtreLocataire.trim().toLowerCase();

    return this.locataires.filter(
      loc => loc.label.toLowerCase().includes(recherche)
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

    this.rapportRecouvrement = null;

    this.recouvrementDateDebut = null;
    this.recouvrementDateFin = null;

    this.recouvrementStatutsData = null;
    this.recouvrementEvolutionData = null;
    this.recouvrementBiensData = null;

    this.rapportMaintenance = null;

    this.maintenanceCategoriesData = null;
    this.maintenancePrioritesData = null;
    this.maintenanceStatutsData = null;
    this.maintenanceEvolutionData = null;
    this.maintenanceBiensData = null;

    this.maintenanceDateDebut = null;
    this.maintenanceDateFin = null;
    this.rapportPatrimoine = null;


    this.rapportResultatFiscal = null;

    this.resultatFiscalComparaisonData = null;
    this.resultatFiscalComparaisonOptions = null;

    this.resultatFiscalCompositionData = null;
    this.resultatFiscalCompositionOptions = null;

    this.isLoading.set(false);

    switch (type) {

      case 'encaissements':
        this.titreModalParametres = 'Choix de la période';
        this.rapportCibleParametres = 'encaissements';
        this.paramDateDebut = undefined;
        this.paramDateFin = undefined;
        this.displayModalParametres = true;
        break;

      case 'encaissement-recouvrement':
        this.titreModalParametres =
          'Période du rapport d’encaissement et de recouvrement';

        this.rapportCibleParametres = 'encaissement-recouvrement';
        this.paramDateDebut = undefined;
        this.paramDateFin = undefined;
        this.displayModalParametres = true;
        break;

      case 'historique-locataire':
        this.titreModalParametres = 'Paiements d’un locataire';
        this.rapportCibleParametres = 'historique-locataire';
        this.LocataireId = null;
        this.filtreLocataire = '';
        this.displayModalParametres = true;
        break;

      case 'contrats':
        this.reinitialiserFiltresContrats();
        this.chargerRapportContrats();
        break;

      case 'impayes':
        this.chargerRapportImpayes();
        break;

      case 'rentabilite':
        this.titreModalParametres =
          'Période du rapport de rentabilité';

        this.rapportCibleParametres = 'rentabilite';
        this.paramDateDebut = undefined;
        this.paramDateFin = undefined;
        this.displayModalParametres = true;
        break;

      case 'etat-locatif':
        this.titreModalParametres =
          'Date du rapport d’état locatif';

        this.rapportCibleParametres = 'etat-locatif';
        this.paramDateRapport = this.getDateFichier();
        this.displayModalParametres = true;
        break;

      case 'charges-biens':
        this.titreModalParametres =
          'Filtres du rapport des charges et dépenses';

        this.rapportCibleParametres = 'charges-biens';
        this.reinitialiserFiltresCharges();
        this.displayModalParametres = true;
        break;

      case 'occupation-vacance':
        this.titreModalParametres =
          'Paramètres du rapport d’occupation et de vacance';

        this.rapportCibleParametres = 'occupation-vacance';
        this.reinitialiserFiltresOccupationVacance();
        this.displayModalParametres = true;
        break;

        case 'maintenance':
          this.titreModalParametres =
            'Période du rapport de maintenance';

          this.rapportCibleParametres = 'maintenance';
          this.paramDateDebut = undefined;
          this.paramDateFin = undefined;
          this.displayModalParametres = true;
          break;

          case 'patrimoine':
            this.chargerRapportPatrimoine();
          break;

        case 'resultat-fiscal':

          this.titreModalParametres =
            'Paramètres du rapport du résultat immobilier après fiscalité';

          this.rapportCibleParametres = 'resultat-fiscal';

          this.displayModalParametres = true;

          break;

      default:
        console.warn('Type de rapport inconnu :', type);
        break;
    }
  }

  // ==========================================================
  // VALIDATION DES DATES
  // ==========================================================

  private datesValides(): boolean {

    if (!this.paramDateDebut || !this.paramDateFin) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Champs requis',
        detail: 'Veuillez renseigner la date de début et la date de fin.'
      });

      return false;
    }

    const dateRegex = /^\d{4}-\d{2}-\d{2}$/;

    if (
      !dateRegex.test(this.paramDateDebut) ||
      !dateRegex.test(this.paramDateFin)
    ) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Format invalide',
        detail: 'Les dates doivent être au format AAAA-MM-JJ.'
      });

      return false;
    }

    if (this.paramDateDebut > this.paramDateFin) {
      this.messageService.add({
        severity: 'warn',
        summary: 'Dates incohérentes',
        detail: 'La date de début ne peut pas être supérieure à la date de fin.'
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
  // RAPPORT DU RÉSULTAT IMMOBILIER APRÈS FISCALITÉ
  // ========================================================
if (this.rapportCibleParametres === 'resultat-fiscal') {

  const societeId = this.authService.currentSocieteId;

  if (!societeId) {
    this.messageService.add({
      severity: 'warn',
      summary: 'Société introuvable',
      detail: 'Impossible de récupérer la société de l’utilisateur connecté.'
    });

    return;
  }

if (!this.paramDateDebut || !this.paramDateFin) {
  this.messageService.add({
    severity: 'warn',
    summary: 'Paramètres manquants',
    detail: 'Veuillez sélectionner une date de début et une date de fin.'
  });
  return;
}

if (this.paramDateDebut > this.paramDateFin) {
  this.messageService.add({
    severity: 'warn',
    summary: 'Période invalide',
    detail: 'La date de début doit être antérieure ou égale à la date de fin.'
  });
  return;
}

  const dateDebut = new Date(this.paramDateDebut);
  const dateFin = new Date(this.paramDateFin);

  if (
    isNaN(dateDebut.getTime()) ||
    isNaN(dateFin.getTime()) ||
    dateDebut > dateFin
  ) {
    this.messageService.add({
      severity: 'warn',
      summary: 'Période invalide',
      detail: 'La date de début doit être antérieure ou égale à la date de fin.'
    });

    return;
  }

  this.displayModalParametres = false;



this.chargerRapportResultatFiscal(
  societeId,
  this.paramDateDebut,
  this.paramDateFin
);

  return;
}
  

    // 1. ENCAISSEMENTS

    if (this.rapportCibleParametres === 'encaissements') {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;
      this.isLoading.set(true);

      const dateDebut = this.paramDateDebut!;
      const dateFin = this.paramDateFin!;

      this.rapportsService
        .getEncaissementsParMode(dateDebut, dateFin)
        .subscribe({

          next: (data) => {
            this.donneesBrutesGlobales = data;
            this.donneesRapport = data?.parMode ?? [];

            this.rapportActifTitre =
              'Encaissements par mode de paiement';

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail: 'Le rapport des encaissements a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {
            console.error('Erreur encaissements :', err);
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: 'Impossible de charger le rapport des encaissements.'
            });
          }
        });

      return;
    }

    // 2. HISTORIQUE LOCATAIRE

    if (this.rapportCibleParametres === 'historique-locataire') {

      if (!this.LocataireId || this.LocataireId.trim() === '') {
        this.messageService.add({
          severity: 'warn',
          summary: 'Locataire requis',
          detail: 'Veuillez sélectionner un locataire avant de générer le rapport.'
        });

        return;
      }

      this.displayModalParametres = false;
      this.isLoading.set(true);

      this.rapportsService
        .getHistoriquePaiementsLocataire(this.LocataireId)
        .subscribe({

          next: (data) => {
            this.donneesBrutesGlobales = data;
            this.donneesRapport = data?.historique ?? [];

            const nomLocataire = [
              data?.locataire?.prenom,
              data?.locataire?.nom
            ].filter(Boolean).join(' ');

            this.rapportActifTitre =
              `Historique des paiements - ${nomLocataire || 'Locataire'}`;

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail: 'L’historique du locataire a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {
            console.error('Erreur historique locataire :', err);
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: 'Impossible de charger l’historique du locataire.'
            });
          }
        });

      return;
    }

    // 3. RENTABILITÉ DES BIENS

    if (this.rapportCibleParametres === 'rentabilite') {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;
      this.isLoading.set(true);

      const dateDebut = this.paramDateDebut!;
      const dateFin = this.paramDateFin!;

      this.rapportsService
        .getRapportRentabilite(dateDebut, dateFin)
        .subscribe({

          next: (data) => {
            this.donneesBrutesGlobales = data;
            this.initialiserGraphiquesRentabilite(data);
            this.donneesRapport = data?.biens ?? [];

            this.rapportActifTitre =
              'Rapport de rentabilité des biens immobiliers';

            this.isLoading.set(false);

            this.messageService.add({
              severity: 'success',
              summary: 'Rapport généré',
              detail: 'Le rapport de rentabilité a été chargé avec succès.'
            });
          },

          error: (err: unknown) => {
            console.error('Erreur rapport rentabilité :', err);
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: 'Impossible de charger le rapport de rentabilité.'
            });
          }
        });

      return;
    }

    // 4. ÉTAT LOCATIF

    if (this.rapportCibleParametres === 'etat-locatif') {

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
              detail: 'Le rapport d’état locatif a été chargé avec succès.'
            });

            this.cdr.detectChanges();
          },

          error: (err: unknown) => {
            console.error('Erreur rapport état locatif :', err);
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: 'Impossible de charger le rapport d’état locatif.'
            });

            this.cdr.detectChanges();
          }
        });

      return;
    }

    // 5. CHARGES ET DÉPENSES

    if (this.rapportCibleParametres === 'charges-biens') {

      const dateRegex = /^\d{4}-\d{2}-\d{2}$/;

      if (this.dateDebutCharges && !dateRegex.test(this.dateDebutCharges)) {
        this.messageService.add({
          severity: 'warn',
          summary: 'Date invalide',
          detail: 'La date de début doit être au format AAAA-MM-JJ.'
        });

        return;
      }

      if (this.dateFinCharges && !dateRegex.test(this.dateFinCharges)) {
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

    // 6. OCCUPATION ET VACANCE

    if (this.rapportCibleParametres === 'occupation-vacance') {

      if (!this.datesValides()) {
        return;
      }

      this.displayModalParametres = false;
      this.chargerRapportOccupationVacance();

      return;
    }

    // 7. ENCAISSEMENT ET RECOUVREMENT

    if (
  this.rapportCibleParametres === 'encaissement-recouvrement'
) {
  if (!this.datesValides()) {
    return;
  }

  const dateDebut = this.paramDateDebut!;
  const dateFin = this.paramDateFin!;

  this.displayModalParametres = false;
  this.isLoading.set(true);

  this.rapportActifTitre =
    'Rapport d’encaissement et de recouvrement';

  this.rapportRecouvrement = null;
  this.donneesRapport = [];
  this.donneesBrutesGlobales = null;

  this.rapportsService
    .obtenirRapportEncaissementRecouvrement(
      dateDebut,
      dateFin
    )
    .subscribe({
      next: rapport => {
        this.rapportRecouvrement = rapport;
        this.donneesBrutesGlobales = rapport;
        this.donneesRapport = rapport?.echeances ?? [];

        this.recouvrementDateDebut = dateDebut;
        this.recouvrementDateFin = dateFin;

        this.initialiserGraphiquesRecouvrement(rapport);

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail: 'Le rapport de recouvrement a été généré avec succès.'
        });

        this.cdr.detectChanges();
      },
      error: erreur => {
        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            erreur?.error?.message ??
            'Impossible de générer le rapport de recouvrement.'
        });

        this.cdr.detectChanges();
      }
    });

  return;
}


// ==========================================================
// 8. RAPPORT DE MAINTENANCE
// ==========================================================

if (this.rapportCibleParametres === 'maintenance') {

  if (!this.datesValides()) {
    return;
  }

  const dateDebut = this.paramDateDebut!;
  const dateFin = this.paramDateFin!;

  this.displayModalParametres = false;
  this.isLoading.set(true);

  this.rapportMaintenance = null;

  this.donneesRapport = [];
  this.donneesBrutesGlobales = null;

  this.maintenanceDateDebut = dateDebut;
  this.maintenanceDateFin = dateFin;

  this.rapportsService
    .getRapportMaintenance(dateDebut, dateFin)
    .subscribe({

      next: rapport => {

        this.rapportMaintenance = rapport;

        this.donneesBrutesGlobales = rapport;
        this.donneesRapport = rapport?.incidentsParBien ?? [];

        this.initialiserGraphiquesMaintenance(rapport);

        this.rapportActifTitre =
          'Rapport de maintenance et de gestion des incidents';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail:
            'Le rapport de maintenance a été chargé avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur rapport maintenance :',
          err
        );

        this.rapportMaintenance = null;

        this.donneesRapport = [];
        this.donneesBrutesGlobales = null;

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de charger le rapport de maintenance.'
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

    this.rapportsService.getRapportContrats().subscribe({

      next: (data) => {
        this.donneesRapport = data ?? [];
        this.donneesBrutesGlobales = data ?? [];

        this.rapportActifTitre = 'Tableau de tous les contrats';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail: 'La liste des contrats a été chargée avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {
        console.error('Erreur rapport contrats :', err);
        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger le rapport des contrats.'
        });

        this.cdr.detectChanges();
      }
    });
  }

private formaterDatePourApi(date: Date | null): string | undefined {
  if (!date) {
    return undefined;
  }

  const annee = date.getFullYear();
  const mois = String(date.getMonth() + 1).padStart(2, '0');
  const jour = String(date.getDate()).padStart(2, '0');

  return `${annee}-${mois}-${jour}`;
}
  
  // ==========================================================
  // RAPPORT DES IMPAYÉS
  // ==========================================================

  chargerRapportImpayes(): void {

    this.isLoading.set(true);

    this.rapportsService.getRapportImpayes().subscribe({

      next: (data) => {
        this.donneesRapport = data?.impayes ?? [];
        this.donneesBrutesGlobales = data;

        this.rapportActifTitre =
          'Liste des impayés après expiration du délai de tolérance';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail: 'Le rapport des impayés a été chargé avec succès.'
        });
      },

      error: (err: unknown) => {
        console.error('Erreur rapport impayés :', err);
        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger le rapport des impayés.'
        });
      }
    });
  }

  // ==========================================================
  // RAPPORT ENCAISSEMENT ET RECOUVREMENT
  // ==========================================================

  chargerRapportEncaissementRecouvrement(
    dateDebut: string,
    dateFin: string
  ): void {

    this.isLoading.set(true);

    this.rapportRecouvrement = null;
    this.donneesRapport = [];
    this.donneesBrutesGlobales = null;

    this.recouvrementDateDebut = dateDebut;
    this.recouvrementDateFin = dateFin;

    this.rapportsService
      .obtenirRapportEncaissementRecouvrement(dateDebut, dateFin)
      .subscribe({

        next: (rapport: RapportEncaissementRecouvrementDto) => {

          this.rapportRecouvrement = rapport;
          this.donneesBrutesGlobales = rapport;
          this.donneesRapport = rapport?.echeances ?? [];

          this.initialiserGraphiquesRecouvrement(rapport);

          this.rapportActifTitre =
            'Rapport d’encaissement et de recouvrement';

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Rapport généré',
            detail:
              'Le rapport d’encaissement et de recouvrement a été chargé avec succès.'
          });

          this.cdr.detectChanges();

          console.log(
            'Rapport encaissement et recouvrement :',
            rapport
          );
        },

        error: (err: unknown) => {

          console.error(
            'Erreur rapport encaissement et recouvrement :',
            err
          );

          this.rapportRecouvrement = null;
          this.donneesRapport = [];
          this.donneesBrutesGlobales = null;

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail:
              'Impossible de charger le rapport d’encaissement et de recouvrement.'
          });

          this.cdr.detectChanges();
        }
      });
  }

  // ==========================================================
  // RAPPORT DES CHARGES ET DÉPENSES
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
          this.donneesRapport = data?.depenses ?? [];

          this.rapportActifTitre =
            'Rapport des charges et dépenses immobilières';

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Rapport généré',
            detail: 'Le rapport des charges et dépenses a été chargé avec succès.'
          });

          this.cdr.detectChanges();
        },

        error: (err: unknown) => {
          console.error('Erreur rapport charges et dépenses :', err);
          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Impossible de charger le rapport des charges et dépenses.'
          });

          this.cdr.detectChanges();
        }
      });
  }

  // ==========================================================
  // RAPPORT OCCUPATION ET VACANCE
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
          this.donneesRapport = data?.biens ?? [];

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
// RAPPORT DU PATRIMOINE IMMOBILIER
// ==========================================================

chargerRapportPatrimoine(): void {

  this.isLoading.set(true);

  this.rapportPatrimoine = null;
  this.donneesRapport = [];
  this.donneesBrutesGlobales = null;

  this.rapportsService
    .getRapportPatrimoine()
    .subscribe({

      next: (rapport: RapportPatrimoineDto) => {

        this.rapportPatrimoine = rapport;

        this.donneesBrutesGlobales = rapport;
        this.donneesRapport = rapport?.biens ?? [];

        // Initialisation des graphiques du patrimoine
        this.initialiserGraphiquesPatrimoine(rapport);

        this.rapportActifTitre =
          'Rapport du patrimoine immobilier et de l’occupation locative';

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Rapport généré',
          detail:
            'Le rapport du patrimoine immobilier a été chargé avec succès.'
        });

        this.cdr.detectChanges();
      },

      error: (err: unknown) => {

        console.error(
          'Erreur rapport patrimoine :',
          err
        );

        this.rapportPatrimoine = null;
        this.donneesRapport = [];
        this.donneesBrutesGlobales = null;

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de charger le rapport du patrimoine immobilier.'
        });

        this.cdr.detectChanges();
      }
    });
}



  // ==========================================================
  // LIBELLÉS DES FILTRES DU RAPPORT DES CONTRATS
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

  // ==========================================================
  // EXPORT PDF
  // ==========================================================


telechargerPdf(): void {

  if (!this.typeRapportActif) {
    this.messageService.add({
      severity: 'warn',
      summary: 'Attention',
      detail: 'Veuillez d’abord générer un rapport.'
    });

    return;
  }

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
    : this.typeRapportActif === 'patrimoine'
      ? this.rapportPatrimoine
      : (
          this.donneesBrutesGlobales ??
          this.donneesRapport
        );

  if (payload === null || payload === undefined) {
    this.messageService.add({
      severity: 'warn',
      summary: 'Attention',
      detail: 'Aucune donnée à exporter.'
    });

    return;
  }

  this.isLoading.set(true);

  // ========================================================
  // 1. PDF SPÉCIFIQUE : RENTABILITÉ
  // ========================================================

  if (this.typeRapportActif === 'rentabilite') {

    if (!this.paramDateDebut || !this.paramDateFin) {
      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Période manquante',
        detail: 'Les dates du rapport de rentabilité sont introuvables.'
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
            detail: 'Le rapport de rentabilité PDF a été généré avec succès.'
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
            detail: 'Impossible de générer le PDF de rentabilité.'
          });
        }
      });

    return;
  }

  // ========================================================
  // 2. PDF SPÉCIFIQUE : ÉTAT LOCATIF
  // ========================================================

  if (this.typeRapportActif === 'etat-locatif') {

    if (
      !this.paramDateRapport ||
      !/^\d{4}-\d{2}-\d{2}$/.test(this.paramDateRapport)
    ) {
      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Date manquante',
        detail: 'La date du rapport d’état locatif est introuvable.'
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
            detail: 'Le rapport d’état locatif PDF a été généré avec succès.'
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
            detail: 'Impossible de générer le PDF de l’état locatif.'
          });
        }
      });

    return;
  }

  // ========================================================
  // 3. PDF SPÉCIFIQUE : ENCAISSEMENT ET RECOUVREMENT
  // ========================================================

  if (this.typeRapportActif === 'encaissement-recouvrement') {

    const dateDebut = this.recouvrementDateDebut;
    const dateFin = this.recouvrementDateFin;

    if (
      !this.rapportRecouvrement ||
      !dateDebut ||
      !dateFin ||
      !/^\d{4}-\d{2}-\d{2}$/.test(dateDebut) ||
      !/^\d{4}-\d{2}-\d{2}$/.test(dateFin) ||
      dateDebut > dateFin
    ) {
      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Période invalide',
        detail:
          'Le rapport doit être chargé avec une période valide avant son export.'
      });

      return;
    }

    this.rapportsService
      .telechargerRapportEncaissementRecouvrementPdf(
        dateDebut,
        dateFin
      )
      .subscribe({

        next: (blob: Blob) => {

          console.log('Réponse PDF recouvrement :', {
            size: blob.size,
            type: blob.type
          });

          if (
            !blob ||
            blob.size === 0 ||
            blob.type !== 'application/pdf'
          ) {
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Réponse PDF invalide',
              detail:
                'Le serveur n’a pas retourné un document PDF valide.'
            });

            return;
          }

          this.telechargerBlob(
            blob,
            `Rapport_Encaissement_Recouvrement_${dateDebut}_${dateFin}.pdf`
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Export terminé',
            detail:
              'Le rapport d’encaissement et de recouvrement PDF a été généré avec succès.'
          });
        },

        error: async (err: any) => {

          console.error(
            'Erreur HTTP export PDF recouvrement :',
            err
          );

          let messageErreur = 'Erreur inconnue du serveur.';

          if (err.error instanceof Blob) {

            try {
              const contenu = await err.error.text();

              try {
                const json = JSON.parse(contenu);

                messageErreur =
                  json.message ??
                  json.Message ??
                  json.title ??
                  contenu;

              } catch {
                messageErreur = contenu || messageErreur;
              }

            } catch {
              messageErreur =
                'Impossible de lire la réponse du serveur.';
            }

          } else {

            messageErreur =
              err.error?.message ??
              err.error?.Message ??
              err.message ??
              messageErreur;
          }

          console.error(
            'Détail de l’erreur PDF :',
            messageErreur
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: `Erreur HTTP ${err.status ?? ''}`,
            detail: messageErreur
          });

          this.cdr.detectChanges();
        }
      });

    return;
  }

  // ========================================================
  // 4. PDF SPÉCIFIQUE : MAINTENANCE ET INTERVENTIONS
  // ========================================================

  if (this.typeRapportActif === 'maintenance') {

    const dateDebut = this.maintenanceDateDebut;
    const dateFin = this.maintenanceDateFin;

    if (
      !this.rapportMaintenance ||
      !dateDebut ||
      !dateFin ||
      !/^\d{4}-\d{2}-\d{2}$/.test(dateDebut) ||
      !/^\d{4}-\d{2}-\d{2}$/.test(dateFin) ||
      dateDebut > dateFin
    ) {
      this.isLoading.set(false);

      this.messageService.add({
        severity: 'warn',
        summary: 'Période invalide',
        detail:
          'Le rapport de maintenance doit être chargé avec une période valide avant son export.'
      });

      return;
    }


    
    this.rapportsService
      .telechargerRapportMaintenancePdf(
        dateDebut,
        dateFin
      )
      .subscribe({

        next: (blob: Blob) => {

          console.log('Réponse PDF maintenance :', {
            size: blob.size,
            type: blob.type
          });

          if (
            !blob ||
            blob.size === 0 ||
            blob.type !== 'application/pdf'
          ) {
            this.isLoading.set(false);

            this.messageService.add({
              severity: 'error',
              summary: 'Réponse PDF invalide',
              detail:
                'Le serveur n’a pas retourné un document PDF valide.'
            });

            return;
          }

          this.telechargerBlob(
            blob,
            `Rapport_Maintenance_${dateDebut}_${dateFin}.pdf`
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'success',
            summary: 'Export terminé',
            detail:
              'Le rapport de maintenance PDF a été généré avec succès.'
          });
        },

        error: async (err: any) => {

          console.error(
            'Erreur HTTP export PDF maintenance :',
            err
          );

          let messageErreur = 'Erreur inconnue du serveur.';

          if (err.error instanceof Blob) {

            try {
              const contenu = await err.error.text();

              try {
                const json = JSON.parse(contenu);

                messageErreur =
                  json.message ??
                  json.Message ??
                  json.title ??
                  contenu;

              } catch {
                messageErreur = contenu || messageErreur;
              }

            } catch {
              messageErreur =
                'Impossible de lire la réponse du serveur.';
            }

          } else {

            messageErreur =
              err.error?.message ??
              err.error?.Message ??
              err.message ??
              messageErreur;
          }

          console.error(
            'Détail de l’erreur PDF maintenance :',
            messageErreur
          );

          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: `Erreur HTTP ${err.status ?? ''}`,
            detail: messageErreur
          });

          this.cdr.detectChanges();
        }
      });

    return;
  }


  // ========================================================
// PDF SPÉCIFIQUE : PATRIMOINE IMMOBILIER
// ========================================================

if (this.typeRapportActif === 'patrimoine') {

  if (
    !this.rapportPatrimoine ||
    !this.rapportPatrimoine.biens
  ) {
    this.isLoading.set(false);

    this.messageService.add({
      severity: 'warn',
      summary: 'Rapport indisponible',
      detail:
        'Veuillez d’abord charger le rapport du patrimoine immobilier.'
    });

    return;
  }

  this.rapportsService
    .telechargerRapportPatrimoinePdf()
    .subscribe({

      next: (blob: Blob) => {

        if (
          !blob ||
          blob.size === 0 ||
          blob.type !== 'application/pdf'
        ) {
          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Réponse PDF invalide',
            detail:
              'Le serveur n’a pas retourné un document PDF valide.'
          });

          return;
        }

        this.telechargerBlob(
          blob,
          `Rapport_Patrimoine_${this.getDateFichier()}.pdf`
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Export terminé',
          detail:
            'Le rapport du patrimoine immobilier PDF a été généré avec succès.'
        });
      },

      error: (err: unknown) => {

        console.error(
          'Erreur téléchargement PDF patrimoine :',
          err
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de générer le PDF du patrimoine immobilier.'
        });

        this.cdr.detectChanges();
      }
    });

  return;
}

// ========================================================
// PDF SPÉCIFIQUE : RÉSULTAT IMMOBILIER APRÈS FISCALITÉ
// ========================================================

if (this.typeRapportActif === 'resultat-fiscal') {

  const societeId = this.authService.currentSocieteId;
  const dateDebut = this.resultatFiscalDateDebut;
  const dateFin = this.resultatFiscalDateFin;

  if (
    !this.rapportResultatFiscal ||
    !societeId ||
    !dateDebut ||
    !dateFin
  ) {
    this.isLoading.set(false);

    this.messageService.add({
      severity: 'warn',
      summary: 'Rapport indisponible',
      detail:
        'Veuillez d’abord générer le rapport fiscal avec une période valide.'
    });

    return;
  }

  this.rapportsService
    .telechargerRapportResultatFiscalPdf(
      societeId,
      dateDebut,
      dateFin
    )
    .subscribe({

      next: (blob: Blob) => {

        if (
          !blob ||
          blob.size === 0 ||
          blob.type !== 'application/pdf'
        ) {
          this.isLoading.set(false);

          this.messageService.add({
            severity: 'error',
            summary: 'Réponse PDF invalide',
            detail:
              'Le serveur n’a pas retourné un document PDF valide.'
          });

          return;
        }

        this.telechargerBlob(
          blob,
          `Rapport_Resultat_Fiscal_${dateDebut}_${dateFin}.pdf`
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'success',
          summary: 'Export terminé',
          detail:
            'Le rapport fiscal PDF a été généré avec succès.'
        });
      },

      error: (err: unknown) => {

        console.error(
          'Erreur téléchargement PDF résultat fiscal :',
          err
        );

        this.isLoading.set(false);

        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail:
            'Impossible de générer le PDF du résultat fiscal.'
        });

        this.cdr.detectChanges();
      }
    });

  return;
}

  // ========================================================
  // 5. EXPORT PDF GÉNÉRIQUE DES AUTRES RAPPORTS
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
          detail: 'Le rapport PDF a été généré avec succès.'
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
          detail: 'Impossible de générer le fichier PDF.'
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

    const url = window.URL.createObjectURL(blob);

    const link = document.createElement('a');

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

    const annee = maintenant.getFullYear();

    const mois = String(
      maintenant.getMonth() + 1
    ).padStart(2, '0');

    const jour = String(
      maintenant.getDate()
    ).padStart(2, '0');

    return `${annee}-${mois}-${jour}`;
  }
}
