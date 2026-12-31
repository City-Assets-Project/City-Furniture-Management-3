import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { guestGuard, roleGuard, scanEntryGuard } from './core/auth/auth.guard';

const staff = [roleGuard()];
const admin = [roleGuard('Admin')];
const inspection = [roleGuard('Admin', 'Inspector')];

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },

  // Public
  { path: 'login', title: 'Sign in | CityAssets', canActivate: [guestGuard], loadComponent: () => import('./features/public/login/login.component').then(m => m.LoginComponent) },
  { path: 'maintenance-access', redirectTo: 'login' },
  { path: 'public-damage-report', title: 'Report damage | CityAssets', loadComponent: () => import('./features/public/public-damage-report/public-damage-report.component').then(m => m.PublicDamageReportComponent) },

  // Everyone who is signed in. The API limits what each role sees.
  { path: 'dashboard', title: 'Dashboard | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/dashboard/dashboard.component').then(m => m.DashboardComponent) },
  { path: 'my-profile', title: 'My profile | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/my-profile/my-profile.component').then(m => m.MyProfileComponent) },
  { path: 'notifications', title: 'Notifications | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/notifications/notifications.component').then(m => m.NotificationsComponent) },
  { path: 'assets-list', title: 'Asset inventory | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/assets-list/assets-list.component').then(m => m.AssetsListComponent) },
  { path: 'assets-map', title: 'Assets map | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/assets-map/assets-map.component').then(m => m.AssetsMapComponent) },
  { path: 'asset-details', title: 'Asset details | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/asset-details/asset-details.component').then(m => m.AssetDetailsComponent) },
  { path: 'work-orders-list', title: 'Work orders | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/work-orders-list/work-orders-list.component').then(m => m.WorkOrdersListComponent) },
  { path: 'work-order-details', redirectTo: ({ queryParams }) => {
    const router = inject(Router);
    const id = Number(queryParams['id']);
    return Number.isSafeInteger(id) && id > 0 ? router.createUrlTree(['/work-orders', id]) : router.createUrlTree(['/work-orders-list']);
  } },
  { path: 'work-orders/:id', title: 'Work order | CityAssets', canActivate: staff, loadComponent: () => import('./features/shared/work-order-details/work-order-details.component').then(m => m.WorkOrderDetailsComponent) },

  // Admin
  { path: 'administration', title: 'Administration | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/administration/administration.component').then(m => m.AdministrationComponent) },
  { path: 'users-list', title: 'Users | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/users-list/users-list.component').then(m => m.UsersListComponent) },
  { path: 'create-user', title: 'Create user | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/create-user/create-user.component').then(m => m.CreateUserComponent) },
  { path: 'edit-user', title: 'Edit user | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/edit-user/edit-user.component').then(m => m.EditUserComponent) },
  { path: 'asset-types-management', title: 'Asset types | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/asset-types-management/asset-types-management.component').then(m => m.AssetTypesManagementComponent) },
  { path: 'districts-management', title: 'Districts | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/districts-management/districts-management.component').then(m => m.DistrictsManagementComponent) },
  { path: 'create-asset', title: 'Register asset | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/create-asset/create-asset.component').then(m => m.CreateAssetComponent) },
  { path: 'edit-asset', title: 'Edit asset | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/edit-asset/edit-asset.component').then(m => m.EditAssetComponent) },
  { path: 'qr-labels', title: 'QR labels | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/qr-labels/qr-labels.component').then(m => m.QrLabelsComponent) },
  { path: 'maintenance-reports', title: 'Maintenance reports | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/maintenance-reports/maintenance-reports.component').then(m => m.MaintenanceReportsComponent) },
  { path: 'audit-logs', title: 'Audit log | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/audit-logs/audit-logs.component').then(m => m.AuditLogsComponent) },
  { path: 'citizen-reports-management', title: 'Citizen reports | CityAssets', canActivate: admin, loadComponent: () => import('./features/admin/citizen-reports-management/citizen-reports-management.component').then(m => m.CitizenReportsManagementComponent) },

  // Admin and inspector
  { path: 'scan-result', redirectTo: ({ queryParams }) => {
    const router = inject(Router);
    const code = queryParams['code'] || queryParams['assetId'] || queryParams['id'];
    return typeof code === 'string' && code
      ? router.createUrlTree(['/new-inspection'], { queryParams: { code } })
      : router.createUrlTree(['/qr-scanner']);
  } },
  { path: 'qr-scanner', title: 'QR scanner | CityAssets', canActivate: inspection, loadComponent: () => import('./features/inspector/qr-scanner/qr-scanner.component').then(m => m.QrScannerComponent) },
  { path: 'new-inspection', title: 'New inspection | CityAssets', canActivate: inspection, loadComponent: () => import('./features/inspector/new-inspection/new-inspection.component').then(m => m.NewInspectionComponent) },
  { path: 'create-work-order', title: 'Create work order | CityAssets', canActivate: inspection, loadComponent: () => import('./features/inspector/create-work-order/create-work-order.component').then(m => m.CreateWorkOrderComponent) },
  // The link inside a printed QR label.
  { path: 'assets/scan/:code', title: 'Report damage | CityAssets', canActivate: [scanEntryGuard], loadComponent: () => import('./features/public/public-damage-report/public-damage-report.component').then(m => m.PublicDamageReportComponent) },

  // Technician
  { path: 'my-work-orders', title: 'My work orders | CityAssets', canActivate: [roleGuard('Technician')], loadComponent: () => import('./features/technician/my-work-orders/my-work-orders.component').then(m => m.MyWorkOrdersComponent) },

  { path: '**', redirectTo: 'dashboard' },
];
