import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  { 
    path: 'login', 
    loadComponent: () => import('./login/login').then(m => m.Login) 
  },
   // Accessible sans authentification après le retour de Fapshi.
  {
    path: 'paiements/confirmation/:paiementId',
    loadComponent: () =>
      import('./paiements/confirmation-paiement/confirmation-paiement')
        .then(m => m.ConfirmationPaiement)
  },
  {
    path: '',
    canActivate: [authGuard],
    children: [
      { 
        path: '', 
        loadComponent: () => import('./dashboard/dashboard').then(m => m.Dashboard),
        children: [
          { path: '', redirectTo: 'home', pathMatch: 'full' },
          { 
            path: 'home', 
            loadComponent: () => import('./dashboard/dashboard-home/dashboard-home').then(m => m.DashboardHome) 
          },
          { 
            path: 'utilisateurs', 
            loadComponent: () => import('./utilisateurs/utilisateurs').then(m => m.Utilisateurs) 
          },
          { 
            path: 'biens', 
            loadComponent: () => import('./biens/biens').then(m => m.Biens) 
          },
          { 
            path: 'biens/fiche/:id', 
            loadComponent: () => import('./biendetails/biendetails').then(m => m.BienDetails) 
          },
          { 
            path: 'contrats', 
            loadComponent: () => import('./contrats/contrats').then(m => m.Contrats) 
          },
          { 
            path: 'paiements', 
            loadComponent: () => import('./paiements/paiements').then(m => m.Paiements) 
          },
          { 
            path: 'demandesvisite', 
            loadComponent: () => import('./demandesvisite/demandesvisite').then(m => m.DemandesVisite) 
          },
          { 
            path: 'rapports', 
            loadComponent: () => import('./rapports/rapports').then(m => m.Rapports) 
          },
          { 
            path: 'parametres', 
            loadComponent: () => import('./parametres/parametres').then(m => m.Parametres) 
          },
          { 
            path: 'profil', 
            loadComponent: () => import('./profil/profil').then(m => m.Profil) 
          },
          { 
            path: 'societes', 
            loadComponent: () => import('./societes/societes').then(m => m.Societes) 
          },
          { 
            path: 'uniteslocatives', 
            loadComponent: () => import('./uniteslocatives/uniteslocatives').then(m => m.UnitesLocatives) 
          },
          { 
            path: 'tickets', 
            loadComponent: () => import('./tickets/tickets').then(m => m.Tickets) 
          },
          { 
            path: 'regimesfiscaux', 
            loadComponent: () => import('./regimesfiscaux/regimesfiscaux').then(m => m.RegimesFiscaux) 
          },
          { 
            path: 'parametresfiscaux', 
            loadComponent: () => import('./parametresfiscaux/parametresfiscaux').then(m => m.ParametresFiscaux) 
          },
          { 
            path: 'tranchesirpp', 
            loadComponent: () => import('./trancheirpp/trancheirpp').then(m => m.TrancheIRPP) 
          },
          { 
            path: 'chargesimmobilieres', 
            loadComponent: () => import('./chargesimmobilieres/chargesimmobilieres').then(m => m.ChargesImmobilieres) 
          },
          { 
            path: 'prestataires', 
            loadComponent: () => import('./prestataires/prestataires').then(m => m.Prestataires) 
          },
          { 
            path: 'valeursfiscalesbiens', 
            loadComponent: () => import('./valeursfiscalesbiens/valeursfiscalesbiens').then(m => m.ValeursFiscalesBiens) 
          },
          { 
            path: 'declarationsfiscales', 
            loadComponent: () => import('./declarationsfiscales/declarationsfiscales').then(m => m.DeclarationsFiscales) 
          },
          { 
            path: 'optionsdeductionfiscales', 
            loadComponent: () => import('./optionsdeductionfiscales/optionsdeductionfiscales').then(m => m.OptionsDeductionFiscales) 
          },
          { 
            path: 'declarationschargesbiens', 
            loadComponent: () => import('./declarationschargesbiens/declarationschargesbiens').then(m => m.DeclarationsChargesBiens) 
          },
          {
            path: 'calculfiscal',
            loadComponent: () =>
              import('./calculfiscal/calculfiscal').then(m => m.Calculfiscal)
          },
          {
            path: 'calculfiscal/:id',
            loadComponent: () =>
              import('./calculfiscal/calculfiscal').then(m => m.Calculfiscal)
          },
           {
            path: 'dossiersfiscaux',
            loadComponent: () =>
              import('./dossiersfiscaux/dossiersfiscaux').then(m => m.DossiersFiscaux)
          },
          {
            path: 'reglementsfiscaux',
            loadComponent: () =>
              import('./reglementsfiscaux/reglementsfiscaux').then(m => m.ReglementsFiscaux)
          },
          {
            path: 'cautions',
            loadComponent: () =>
              import('./cautions/cautions').then(m => m.Cautions)
          },
        ]
      }
    ]
  },
  { path: '**', redirectTo: 'login' }
];