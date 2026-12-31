import { Role } from '../shared/maintenance/maintenance-models';

interface NavLink { path: string; label: string; icon: string; roles?: Role[]; }
interface NavGroup { label: string; links: NavLink[]; }

interface AdminSection {
  link: NavLink;
  tabs?: NavLink[];
  related?: string[];
}

const ADMIN_SECTIONS: AdminSection[] = [
  { link: { path: '/dashboard', label: 'Dashboard', icon: 'dashboard' } },
  {
    link: { path: '/work-orders-list', label: 'Work orders', icon: 'assignment' },
    tabs: [
      { path: '/work-orders-list', label: 'Work orders', icon: 'assignment' },
      { path: '/maintenance-reports', label: 'Maintenance reports', icon: 'bar_chart' },
    ],
    related: ['/work-orders', '/work-order-details', '/create-work-order'],
  },
  {
    link: { path: '/assets-list', label: 'Assets', icon: 'inventory_2' },
    tabs: [
      { path: '/assets-list', label: 'Inventory', icon: 'inventory_2' },
      { path: '/assets-map', label: 'Map', icon: 'map' },
      { path: '/qr-labels', label: 'Print QR labels', icon: 'qr_code_2' },
      { path: '/new-inspection', label: 'New inspection', icon: 'fact_check' },
      { path: '/qr-scanner', label: 'Scan a tag', icon: 'qr_code_scanner' },
    ],
    related: ['/asset-details', '/create-asset', '/edit-asset', '/scan-result'],
  },
  { link: { path: '/citizen-reports-management', label: 'Citizen reports', icon: 'campaign' } },
  {
    link: { path: '/administration', label: 'Administration', icon: 'settings' },
    tabs: [
      { path: '/administration', label: 'Overview', icon: 'settings' },
      { path: '/users-list', label: 'Users', icon: 'group' },
      { path: '/asset-types-management', label: 'Asset types', icon: 'category' },
      { path: '/districts-management', label: 'Districts', icon: 'location_city' },
      { path: '/audit-logs', label: 'Audit log', icon: 'history' },
    ],
    related: ['/create-user', '/edit-user'],
  },
];

export function adminSectionFor(url: string): AdminSection | undefined {
  const path = url.split(/[?#]/, 1)[0];
  return ADMIN_SECTIONS.find(section => section.link.path === path
    || section.tabs?.some(tab => tab.path === path)
    || section.related?.some(prefix => path === prefix || path.startsWith(`${prefix}/`)));
}

/** No `roles` = everyone who is signed in. Keep it in step with the guards in app.routes.ts. */
const GROUPS: NavGroup[] = [
  { label: 'Overview', links: [
    { path: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
    { path: '/notifications', label: 'Notifications', icon: 'notifications' },
  ] },
  { label: 'Field operations', links: [
    { path: '/my-work-orders', label: 'My work orders', icon: 'assignment', roles: ['Technician'] },
    { path: '/work-orders-list', label: 'Work orders', icon: 'assignment', roles: ['Inspector'] },
    { path: '/assets-list', label: 'Asset inventory', icon: 'inventory_2' },
    { path: '/assets-map', label: 'Assets map', icon: 'map' },
    { path: '/qr-scanner', label: 'QR scanner', icon: 'qr_code_scanner', roles: ['Inspector'] },
    { path: '/new-inspection', label: 'New inspection', icon: 'fact_check', roles: ['Inspector'] },
  ] },
];

export function navigationFor(role: Role): NavGroup[] {
  if (role === 'Admin') return [{ label: '', links: ADMIN_SECTIONS.map(section => section.link) }];
  return GROUPS.map(group => ({ ...group, links: group.links.filter(link => !link.roles || link.roles.includes(role)) }))
    .filter(group => group.links.length > 0);
}
