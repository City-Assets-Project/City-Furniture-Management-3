import { Injectable, signal } from '@angular/core';

export type Collection = 'assets' | 'users' | 'types' | 'districts' | 'inspections' | 'orders' | 'reports' | 'notifications' | 'audit';
export interface Entry {
  id: string;
  [key: string]: string;
}

const initial: Record<Collection, Entry[]> = {
  assets: [
    { id: 'AST-101', name: 'North Avenue streetlight', type: 'Streetlight', district: 'North District', status: 'Active', condition: '4', latitude: '31.975', longitude: '35.915', notes: 'Next to the bus stop' },
    { id: 'AST-102', name: 'Riverside park bench', type: 'Park furniture', district: 'Central District', status: 'UnderMaintenance', condition: '2', latitude: '31.953', longitude: '35.928', notes: 'East entrance' },
    { id: 'AST-103', name: 'Market Square traffic signal', type: 'Traffic signal', district: 'Central District', status: 'Active', condition: '5', latitude: '31.945', longitude: '35.933' },
  ],
  users: [
    { id: 'USR-101', name: 'Maya Haddad', email: 'maya@example.com', role: 'Administrator', status: 'Active', specialty: '' },
    { id: 'USR-102', name: 'Omar Saleh', email: 'omar@example.com', role: 'Technician', status: 'Active', specialty: 'Park furniture' },
    { id: 'USR-103', name: 'Lina Nasser', email: 'lina@example.com', role: 'Inspector', status: 'Active', specialty: '' },
  ],
  types: [
    { id: 'TYP-101', name: 'Streetlight' },
    { id: 'TYP-102', name: 'Park furniture' },
    { id: 'TYP-103', name: 'Traffic signal' },
  ],
  districts: [{ id: 'DST-101', name: 'North District' }, { id: 'DST-102', name: 'Central District' }],
  inspections: [{ id: 'INS-101', asset: 'AST-102', condition: '2', notes: 'Replace cracked seat slat' }],
  orders: [{ id: 'WO-101', name: 'Repair park bench', asset: 'AST-102', inspection: 'INS-101', status: 'Assigned', technician: 'USR-102', priority: 'High' }],
  reports: [{ id: 'REP-101', name: 'Loose streetlight cover', location: 'North Avenue', notes: 'Cover is loose above the bus stop.', status: 'New' }],
  notifications: [{ id: 'NOT-101', name: 'Park bench repair assigned', notes: 'WO-101 was assigned to Omar Saleh.', status: 'Unread' }],
  audit: [],
};

@Injectable({ providedIn: 'root' })
export class DemoStore {
  private readonly state = signal(this.read());
  readonly currentUser = signal(localStorage.getItem('cityassets-user') ?? 'USR-101');

  rows(collection: Collection): Entry[] { return this.state()[collection]; }

  find(collection: Collection, id: string): Entry | undefined {
    return this.rows(collection).find(row => row.id === id);
  }

  selectUser(id: string): void {
    localStorage.setItem('cityassets-user', id);
    this.currentUser.set(id);
  }

  save(collection: Collection, values: Omit<Entry, 'id'>, id?: string, assetUpdate?: Entry): Entry {
    const prefix = { assets: 'AST', users: 'USR', types: 'TYP', districts: 'DST', inspections: 'INS', orders: 'WO', reports: 'REP', notifications: 'NOT', audit: 'AUD' }[collection];
    const entry: Entry = { ...this.find(collection, id ?? ''), ...values, id: id ?? this.id(prefix) };
    const rows = this.rows(collection);
    const updated = rows.some(row => row.id === entry.id)
      ? rows.map(row => row.id === entry.id ? entry : row)
      : [entry, ...rows];
    const notes = (id ? 'Updated ' : 'Created ') + entry.id;
    const state = { ...this.state(), [collection]: updated };
    if (assetUpdate) {
      state.assets = state.assets.map(asset => asset.id === assetUpdate.id ? { ...asset, ...assetUpdate } : asset);
    }
    state.audit = [{ id: this.id('AUD'), name: notes, date: new Date().toISOString(), actor: this.currentUser() }, ...state.audit];
    if (collection === 'orders' || (collection === 'reports' && !id)) {
      state.notifications = [{ id: this.id('NOT'), name: notes, notes: entry.name, status: 'Unread' }, ...state.notifications];
    }
    localStorage.setItem('cityassets-data-v1', JSON.stringify(state));
    this.state.set(state);
    return entry;
  }

  private id(prefix: string): string {
    return prefix + '-' + crypto.randomUUID().slice(0, 8).toUpperCase();
  }

  private read(): Record<Collection, Entry[]> {
    try {
      return { ...initial, ...JSON.parse(localStorage.getItem('cityassets-data-v1') ?? '{}') };
    } catch {
      return initial;
    }
  }
}
