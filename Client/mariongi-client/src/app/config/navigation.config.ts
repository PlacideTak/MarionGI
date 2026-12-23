
import { NavItem } from '../dashboard/dashboard.models';
import { ROLES } from '../models/gestimmo.models';

const ADMIN_ROLES = [
  ROLES.Administrateur,
  ROLES.Admin
];

const GESTION_ROLES = [
  ROLES.Administrateur,
  ROLES.Admin,
  ROLES.Gestionnaire
];

const LOCATION_ROLES = [
  ROLES.Administrateur,
  ROLES.Admin,
  ROLES.Gestionnaire,
  ROLES.Locataire
];

export const APP_NAV_ITEMS: NavItem[] = [
  {
    label: 'Tableau de bord',
    icon: 'pi pi-home',
    route: 'home'
  },
  {
    label: 'Patrimoine immobilier',
    icon: 'pi pi-building',
    children: [
      {
        label: 'Sociétés',
        icon: 'pi pi-building',
        route: 'societes',
        roles: ADMIN_ROLES
      },
      {
        label: 'Biens immobiliers',
        icon: 'pi pi-building',
        route: 'biens',
        roles: ADMIN_ROLES
      },
      {
        label: 'Unités locatives',
        icon: 'pi pi-th-large',
        route: 'uniteslocatives',
        roles: [
          ...GESTION_ROLES,
          ROLES.Agent,
          ROLES.Locataire
        ]
      },
      {
        label: 'Demandes de visite',
        icon: 'pi pi-calendar',
        route: 'demandesvisite',
        roles: [
          ...GESTION_ROLES,
          ROLES.Agent
        ]
      }
    ]
  },
  {
    label: 'Gestion locative',
    icon: 'pi pi-key',
    children: [
      {
        label: 'Contrats',
        icon: 'pi pi-file',
        route: 'contrats',
        roles: LOCATION_ROLES
      },
      {
        label: 'Gestion des cautions',
        icon: 'pi pi-wallet',
        route: 'cautions',
        roles: GESTION_ROLES
      },
      {
        label: 'Incidents / Tickets',
        icon: 'pi pi-wrench',
        route: 'tickets',
        roles: LOCATION_ROLES
      },
      {
        label: 'Prestataires',
        icon: 'pi pi-briefcase',
        route: 'prestataires',
        roles: GESTION_ROLES
      }
    ]
  },
  {
    label: 'Fiscalité',
    icon: 'pi pi-calculator',
    children: [

      // 1. CONFIGURATION FISCALE
      {
        label: 'Régimes fiscaux',
        icon: 'pi pi-briefcase',
        route: 'regimesfiscaux',
        roles: GESTION_ROLES
      },
      {
        label: 'Paramètres fiscaux',
        icon: 'pi pi-cog',
        route: 'parametresfiscaux',
        roles: GESTION_ROLES
      },
      {
        label: 'Tranches IRPP',
        icon: 'pi pi-percentage',
        route: 'tranchesirpp',
        roles: GESTION_ROLES
      },
      {
        label: 'Valeurs fiscales des biens',
        icon: 'pi pi-chart-line',
        route: 'valeursfiscalesbiens',
        roles: GESTION_ROLES
      },
      {
        label: 'Options de déduction',
        icon: 'pi pi-sliders-h',
        route: 'optionsdeductionfiscales',
        roles: GESTION_ROLES
      },

      // 2. GESTION DES CHARGES
      {
        label: 'Charges immobilières',
        icon: 'pi pi-wallet',
        route: 'chargesimmobilieres',
        roles: GESTION_ROLES
      },
      // 3. DÉCLARATIONS ET CALCULS
      {
        label: 'Déclarations fiscales',
        icon: 'pi pi-file-edit',
        route: 'declarationsfiscales',
        roles: GESTION_ROLES
      },
      {
        label: 'Affectation des charges',
        icon: 'pi pi-list',
        route: 'declarationschargesbiens',
        roles: GESTION_ROLES
      },      
      {
        label: 'Calcul fiscal',
        icon: 'pi pi-calculator',
        route: 'calculfiscal',
        roles: GESTION_ROLES
      },
      {
        label: 'Dossiers fiscaux',
        icon: 'pi pi-folder',
        route: 'dossiersfiscaux',
        roles: GESTION_ROLES
      },

      // 4. RÈGLEMENTS
      {
        label: 'Règlements fiscaux',
        icon: 'pi pi-money-bill',
        route: 'reglementsfiscaux',
        roles: GESTION_ROLES
      }
    ]
  },
  {
    label: 'Rapports et analyses',
    icon: 'pi pi-chart-bar',
    children: [
      {
        label: 'Rapports',
        icon: 'pi pi-file-pdf',
        route: 'rapports',
        roles: GESTION_ROLES
      },
      {
        label: 'Paiements',
        icon: 'pi pi-wallet',
        route: 'paiements',
        roles: LOCATION_ROLES
      }
    ]
  },
  {
    label: 'Administration',
    icon: 'pi pi-shield',
    children: [
      {
        label: 'Utilisateurs et rôles',
        icon: 'pi pi-users',
        route: 'utilisateurs',
        roles: ADMIN_ROLES
      }
    ]
  }
];
