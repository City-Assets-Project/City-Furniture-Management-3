import { Role } from '../shared/maintenance/maintenance-models';

interface NavLink { path: string; label: string; icon: string; roles?: Role[]; }
interface NavGroup { label: string; links: NavLink[]; }

/** No `roles` = everyone who is signed in. Keep it in step with the guards in app.routes.ts. */
const GROUPS: NavGroup[] = [
  { label: 'Overview', links: [
    { path: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
    { path: '/notifications', label: 'Notifications', icon: 'notifications' },
    { path: '/maintenance-reports', label: 'Maintenance reports', icon: 'bar_chart', roles: ['Admin'] },
  ] },
  { label: 'Field operations', links: [
    { path: '/my-work-orders', label: 'My work orders', icon: 'assignment', roles: ['Technician'] },
    { path: '/work-orders-list', label: 'Work orders', icon: 'assignment', roles: ['Admin', 'Inspector'] },
    { path: '/assets-list', label: 'Asset inventory', icon: 'inventory_2' },
    { path: '/assets-map', label: 'Assets map', icon: 'map' },
    { path: '/qr-scanner', label: 'QR scanner', icon: 'qr_code_scanner', roles: ['Admin', 'Inspector'] },
    { path: '/new-inspection', label: 'New inspection', icon: 'fact_check', roles: ['Admin', 'Inspector'] },
    { path: '/qr-labels', label: 'QR labels', icon: 'qr_code_2', roles: ['Admin'] },
  ] },
  { label: 'Administration', links: [
    { path: '/citizen-reports-management', label: 'Citizen reports', icon: 'campaign', roles: ['Admin'] },
    { path: '/users-list', label: 'Users', icon: 'group', roles: ['Admin'] },
    { path: '/asset-types-management', label: 'Asset types', icon: 'category', roles: ['Admin'] },
    { path: '/districts-management', label: 'Districts', icon: 'location_city', roles: ['Admin'] },
    { path: '/audit-logs', label: 'Audit log', icon: 'history', roles: ['Admin'] },
  ] },
];

export function navigationFor(role: Role): NavGroup[] {
  return GROUPS.map(group => ({ ...group, links: group.links.filter(link => !link.roles || link.roles.includes(role)) }))
    .filter(group => group.links.length > 0);
}
