import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { DemoStore } from './core/demo-store';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <div class="shell">
      <aside class="sidebar">
        <a class="brand" routerLink="/dashboard"><span class="brand-icon" aria-hidden="true">▥</span> CityAssets</a>
        <nav aria-label="Main navigation">
          @for (group of navigation; track group.label) {
            <div class="nav-group"><p>{{ group.label }}</p>
              @for (item of group.links; track item[0]) {
                <a [routerLink]="['/', item[0]]" routerLinkActive="active" ariaCurrentWhenActive="page"><span aria-hidden="true">{{ item[2] }}</span> {{ item[1] }}</a>
              }
            </div>
          }
        </nav>
      </aside>
      <div class="workspace">
        <header class="topbar"><span>Municipal operations</span><div><a routerLink="/notifications">Notifications</a><a class="identity" routerLink="/my-profile">{{ store.find('users', store.currentUser())?.['name'] ?? 'My profile' }}</a><a routerLink="/login">Demo account</a><a routerLink="/maintenance-access">Maintenance sign-in</a></div></header>
        <main class="main" id="content"><router-outlet /></main>
      </div>
    </div>
  `,
})
export class AppComponent {
  readonly store = inject(DemoStore);
  readonly navigation = [
    { label: 'Overview', links: [['dashboard', 'Dashboard', '◫'], ['notifications', 'Notifications', '◉'], ['maintenance-reports', 'Maintenance reports', '▤']] },
    { label: 'Field operations', links: [['assets-list', 'Asset inventory', '▦'], ['assets-map', 'Assets map', '◇'], ['qr-labels', 'QR labels', '▧'], ['qr-scanner', 'QR scanner', '⊡'], ['new-inspection', 'New inspection', '＋'], ['work-orders-list', 'Work orders', '☷'], ['my-work-orders', 'My work orders', '▣']] },
    { label: 'Administration', links: [['users-list', 'Users', '♙'], ['asset-types-management', 'Asset types', '▥'], ['districts-management', 'Districts', '◈'], ['audit-logs', 'Audit log', '◷'], ['citizen-reports-management', 'Citizen reports', '▱'], ['public-damage-report', 'Report damage', '⚑']] },
  ];
}
