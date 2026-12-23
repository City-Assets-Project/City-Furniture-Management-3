import { Collection } from './demo-store';

export interface Field {
  key: string;
  label: string;
  type?: string;
  options?: string[];
  source?: Collection;
  optional?: boolean;
  min?: number;
  max?: number;
}

interface Page {
  title: string;
  description: string;
  kind: 'dashboard' | 'list' | 'form' | 'detail' | 'settings' | 'map' | 'labels' | 'scan' | 'login' | 'report';
  collection?: Collection;
  fields?: Field[];
  columns?: string[];
  detail?: string;
  create?: string;
  edit?: string;
  back?: string;
}

const name = { key: 'name', label: 'Name' };
const notes = { key: 'notes', label: 'Notes', type: 'textarea', optional: true };
const asset: Field = { key: 'asset', label: 'Asset', source: 'assets' };
const condition: Field = { key: 'condition', label: 'Condition (1–5)', type: 'number', min: 1, max: 5 };
const assetFields: Field[] = [
  name, { key: 'type', label: 'Asset type', source: 'types' },
  { key: 'district', label: 'District', source: 'districts' }, condition,
  { key: 'latitude', label: 'Latitude', type: 'number', min: -90, max: 90 },
  { key: 'longitude', label: 'Longitude', type: 'number', min: -180, max: 180 }, notes,
];
const userFields: Field[] = [
  name, { key: 'email', label: 'Email', type: 'email' },
  { key: 'role', label: 'Role', options: ['Administrator', 'Inspector', 'Technician'] },
  { key: 'specialty', label: 'Specialty', source: 'types', optional: true },
  { key: 'status', label: 'Status', options: ['Active', 'Inactive'] },
];
const assetForm = { kind: 'form', collection: 'assets', fields: assetFields, back: 'assets-list' } as const;
const userForm = { kind: 'form', collection: 'users', fields: userFields, back: 'users-list' } as const;
const ordersList = { kind: 'list', collection: 'orders', columns: ['id', 'name', 'asset', 'priority', 'technician', 'status'], detail: 'work-order-details' } as const;
export const pages: Record<string, Page> = {
  dashboard: { title: 'Operations dashboard', description: 'Monitor city assets, inspections and maintenance.', kind: 'dashboard' },
  login: { title: 'Sign in to the demo', description: 'Choose a demo account to explore the workspace.', kind: 'login' },
  'my-profile': { title: 'My profile', description: 'Update your demo account information.', kind: 'form', collection: 'users', fields: userFields.slice(0, 2) },
  'users-list': { title: 'Users', description: 'Manage city staff and technician specialties.', kind: 'list', collection: 'users', columns: ['name', 'email', 'role', 'specialty', 'status'], create: 'create-user', detail: 'edit-user' },
  'create-user': { ...userForm, title: 'Create user', description: 'Add a staff member to the directory.' },
  'edit-user': { ...userForm, title: 'Edit user', description: 'Update an account, role or specialty.' },
  'asset-types-management': { title: 'Asset types', description: 'Manage categories used by assets and technician specialties.', kind: 'settings', collection: 'types' },
  'districts-management': { title: 'Districts', description: 'Maintain the list of city districts.', kind: 'settings', collection: 'districts' },
  'assets-list': { title: 'Asset inventory', description: 'Find and manage municipal infrastructure.', kind: 'list', collection: 'assets', columns: ['id', 'name', 'type', 'district', 'condition', 'status'], create: 'create-asset', detail: 'asset-details' },
  'assets-map': { title: 'Assets map', description: 'Explore assets with recorded coordinates.', kind: 'map' },
  'asset-details': { title: 'Asset details', description: 'Review location, condition and asset history.', kind: 'detail', collection: 'assets', edit: 'edit-asset', back: 'assets-list' },
  'create-asset': { ...assetForm, title: 'Register asset', description: 'Add an asset to the city inventory.' },
  'edit-asset': { ...assetForm, title: 'Edit asset', description: 'Update asset information and coordinates.' },
  'qr-labels': { title: 'QR labels', description: 'Generate and print a scannable label for an asset.', kind: 'labels' },
  'scan-result': { title: 'Scan result', description: 'Review the scanned asset and start an inspection.', kind: 'detail', collection: 'assets', back: 'qr-scanner' },
  'qr-scanner': { title: 'QR scanner', description: 'Upload a QR image or enter the asset ID from a label.', kind: 'scan' },
  'new-inspection': { title: 'New inspection', description: 'Record the current condition of a city asset.', kind: 'form', collection: 'inspections', fields: [asset, condition, notes] },
  'work-orders-list': { ...ordersList, columns: [...ordersList.columns], title: 'Work orders', description: 'Track maintenance from assignment to verification.', create: 'create-work-order' },
  'my-work-orders': { ...ordersList, columns: [...ordersList.columns], title: 'My work orders', description: 'Review work assigned to your demo account.' },
  'work-order-details': { title: 'Work order details', description: 'Review progress and record the next maintenance step.', kind: 'detail', collection: 'orders', back: 'work-orders-list' },
  'create-work-order': { title: 'Create work order', description: 'Open a maintenance job from an inspection.', kind: 'form', collection: 'orders', fields: [name, { key: 'inspection', label: 'Inspection', source: 'inspections' }, { key: 'priority', label: 'Priority', options: ['Low', 'Normal', 'High', 'Urgent'] }, notes], back: 'work-orders-list' },
  notifications: { title: 'Notifications', description: 'Keep up with work orders and incoming reports.', kind: 'list', collection: 'notifications', columns: ['name', 'notes', 'status'] },
  'maintenance-reports': { title: 'Maintenance reports', description: 'Review status totals and export work orders as CSV.', kind: 'report' },
  'audit-logs': { title: 'Audit log', description: 'Review changes saved in this browser.', kind: 'list', collection: 'audit', columns: ['date', 'name', 'actor'] },
  'public-damage-report': { title: 'Report city asset damage', description: 'Tell city staff about damage to public infrastructure.', kind: 'form', collection: 'reports', fields: [{ ...name, label: 'What happened?' }, { key: 'location', label: 'Location' }, { ...notes, label: 'Description', optional: false }, { key: 'email', label: 'Contact email', type: 'email', optional: true }] },
  'citizen-reports-management': { title: 'Citizen reports', description: 'Review and resolve reports from residents.', kind: 'list', collection: 'reports', columns: ['name', 'location', 'notes', 'status'] },
};
