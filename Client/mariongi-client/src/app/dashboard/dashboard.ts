import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule, NgTemplateOutlet } from '@angular/common';
import {
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet
} from '@angular/router';

import { ButtonModule } from 'primeng/button';
import { MenuModule } from 'primeng/menu';
import { AvatarModule } from 'primeng/avatar';
import { DividerModule } from 'primeng/divider';
import { DrawerModule } from 'primeng/drawer';
import type { MenuItem } from 'primeng/api';

import { AuthService } from '../login/auth.service';
import { APP_NAV_ITEMS } from '../config/navigation.config';
import { ROLES } from '../models/gestimmo.models';
import { NavItem } from './dashboard.models';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    NgTemplateOutlet,
    RouterLink,
    RouterLinkActive,
    ButtonModule,
    MenuModule,
    AvatarModule,
    DividerModule,
    DrawerModule,
    RouterOutlet
  ],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);

  readonly mobileSidebarVisible = signal(false);

  // Groupe de navigation ouvert manuellement.
  readonly expandedMenus = signal<string[]>([]);

  /**
   * Filtre les éléments de navigation selon les rôles.
   * Les sous-menus sont filtrés individuellement.
   * Un groupe vide après filtrage n'est pas affiché.
   */
  private filterNavItems(items: NavItem[]): NavItem[] {
    return items
      .map(item => {
        if (item.children?.length) {
          const visibleChildren = this.filterNavItems(item.children);

          if (visibleChildren.length === 0) {
            return null;
          }

          return {
            ...item,
            children: visibleChildren
          };
        }

        if (!item.roles || item.roles.length === 0) {
          return item;
        }

        return this.authService.hasRole(item.roles)
          ? item
          : null;
      })
      .filter((item): item is NavItem => item !== null);
  }

  readonly navItems = computed(() => {
    return this.filterNavItems(APP_NAV_ITEMS);
  });

  // Informations de l'utilisateur connecté.
  readonly currentUser = computed(() => {
    const user = this.authService.currentUser();

    return {
      name: user
        ? `${user.prenom} ${user.nom}`.trim() || user.email
        : 'Utilisateur',
      role: user ? user.role : '',
    };
  });

  readonly userInitials = computed(() => {
    const name = this.currentUser().name.trim();

    if (!name) {
      return 'U';
    }

    const parts = name.split(' ');

    return parts.length > 1
      ? `${parts[0].charAt(0)}${parts[1].charAt(0)}`.toUpperCase()
      : name.charAt(0).toUpperCase();
  });

  // Vérifie si l'utilisateur est administrateur.
  readonly isAdmin = computed(() => {
    return this.authService.hasRole([
      ROLES.Administrateur,
      ROLES.Admin
    ]);
  });

  // Menu utilisateur.
  readonly userMenuItems = computed<MenuItem[]>(() => {
    const items: MenuItem[] = [
      {
        label: 'Mon profil',
        icon: 'pi pi-user',
        command: () => this.router.navigate(['/profil'])
      }
    ];

    if (this.isAdmin()) {
      items.push({
        label: 'Paramètres',
        icon: 'pi pi-cog',
        command: () => this.router.navigate(['/parametres'])
      });
    }

    items.push(
      { separator: true },
      {
        label: 'Déconnexion',
        icon: 'pi pi-sign-out',
        command: () => this.logout()
      }
    );

    return items;
  });

  // Ouvre ou ferme un groupe de navigation.
  toggleMenu(label: string): void {
    this.expandedMenus.update(current => {
      return current.includes(label)
        ? current.filter(item => item !== label)
        : [...current, label];
    });
  }

  /**
   * Détermine si un groupe contient la route actuellement active.
   * Le groupe reste automatiquement ouvert lorsque l'une de ses
   * pages est affichée.
   */
  isGroupActive(item: NavItem): boolean {
    if (!item.children?.length) {
      return false;
    }

    return item.children.some(child => {
      if (!child.route) {
        return false;
      }

      const route = this.router.createUrlTree([child.route]);

      return this.router.isActive(route, {
        paths: 'subset',
        queryParams: 'ignored',
        matrixParams: 'ignored',
        fragment: 'ignored'
      });
    });
  }

  isMenuExpanded(item: NavItem): boolean {
    return this.expandedMenus().includes(item.label)
      || this.isGroupActive(item);
  }

  toggleMobileSidebar(): void {
    this.mobileSidebarVisible.update(value => !value);
  }

  closeMobileSidebar(): void {
    this.mobileSidebarVisible.set(false);
  }

  private logout(): void {
    this.authService.logout();

    this.router.navigate(['/login'], {
      replaceUrl: true
    });
  }

  readonly canViewDashboardHome = computed(() => {
    return this.authService.hasRole([
      ROLES.Administrateur,
      ROLES.Admin,
      ROLES.Gestionnaire
    ]);
  });
}