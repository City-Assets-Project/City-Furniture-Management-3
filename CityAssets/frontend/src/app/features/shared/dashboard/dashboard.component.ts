import { Component, computed, inject } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { CityApi } from '../../../core/api/city-api';
import { Role } from '../../../shared/maintenance/maintenance-models';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { DashboardChartsComponent } from './dashboard-charts.component';

interface Tile { label: string; value: number; link: string; params?: Record<string, string>; alert?: boolean; icon: string; }
interface Home { title: string; intro: string; action: { label: string; icon: string; link: string }; shortcuts: { label: string; icon: string; link: string }[]; }

const HOMES: Record<Role, Home> = {
  Admin: {
    title: 'Operations dashboard', intro: 'See what needs attention across the city.',
    action: { label: 'Register asset', icon: 'add', link: '/create-asset' },
    shortcuts: [],
  },
  Inspector: {
    title: 'District dashboard', intro: 'Assets and maintenance in your district.',
    action: { label: 'Scan a tag', icon: 'qr_code_scanner', link: '/qr-scanner' },
    shortcuts: [
      { label: 'Record an inspection', icon: 'fact_check', link: '/new-inspection' },
      { label: 'Create a work order', icon: 'assignment_add', link: '/create-work-order' },
      { label: 'See assets on the map', icon: 'map', link: '/assets-map' },
    ],
  },
  Technician: {
    title: 'My work', intro: 'Work orders assigned to you.',
    action: { label: 'Open my work orders', icon: 'assignment', link: '/my-work-orders' },
    shortcuts: [
      { label: 'See assets on the map', icon: 'map', link: '/assets-map' },
      { label: 'Read notifications', icon: 'notifications', link: '/notifications' },
    ],
  },
};

/** The home page after sign-in. Each role gets its own numbers, actions and links. */
@Component({ selector: 'app-dashboard', standalone: true, imports: [DatePipe, DecimalPipe, RouterLink, LabelPipe, LoadStateComponent, DashboardChartsComponent], templateUrl: './dashboard.component.html' })
export class DashboardComponent {
  private readonly api = inject(CityApi);
  readonly auth = inject(AuthService);
  readonly denied = inject(ActivatedRoute).snapshot.queryParamMap.has('denied');
  readonly home = computed(() => HOMES[this.auth.user()?.role ?? 'Technician']);
  readonly state = new Loader(() => this.api.dashboard());
  readonly orders = computed(() => (this.auth.user()?.role === 'Technician' ? '/my-work-orders' : '/work-orders-list'));
  readonly isAdmin = computed(() => this.auth.user()?.role === 'Admin');

  readonly tiles = computed((): Tile[] => {
    const d = this.state.data();
    if (!d || !this.isAdmin()) return [];
    return [
      { label: 'Overdue work orders', icon: 'schedule', value: d.overdueOrders, link: this.orders(), params: { overdue: 'true' }, alert: d.overdueOrders > 0 },
      { label: 'Repairs to verify', icon: 'fact_check', value: d.awaitingVerification, link: this.orders(), params: { status: 'Completed' } },
      { label: 'New citizen reports', icon: 'campaign', value: d.newCitizenReports ?? 0, link: '/citizen-reports-management' },
    ];
  });

  readonly conditions = computed(() => {
    const d = this.state.data();
    if (!d?.conditions) return [];
    const { good, fair, poor, notInspected } = d.conditions;
    return [
      { label: 'Good', hint: 'rated 4 or 5', key: 'good', count: good }, { label: 'Fair', hint: 'rated 3', key: 'fair', count: fair },
      { label: 'Poor', hint: 'rated 1 or 2', key: 'poor', count: poor }, { label: 'Not inspected', hint: 'no rating yet', key: 'none', count: notInspected },
    ].map(row => ({ ...row, share: d.totalAssets ? (row.count / d.totalAssets) * 100 : 0 }));
  });
  readonly districtParams = computed(() => { const user = this.auth.user(); return user?.role === 'Inspector' && user.districtId ? { districtId: user.districtId } : {}; });

  constructor() { void this.state.load(); }
}
