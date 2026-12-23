import { Component, DestroyRef, inject, Input, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import QRCode from 'qrcode';
import jsQR from 'jsqr';
import { Collection, DemoStore, Entry } from '../core/demo-store';
import { Field, pages } from '../core/pages';

@Component({
  selector: 'app-workspace-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './workspace-page.component.html',
})
export class WorkspacePageComponent implements OnInit {
  @Input({ required: true }) pageKey!: string;
  readonly store = inject(DemoStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly sanitizer = inject(DomSanitizer);
  get page() { return pages[this.pageKey]; }

  selected = '';
  draft: Record<string, string> = {};
  filter = '';
  message = '';
  error = '';
  qr = '';
  labelId = '';
  scanId = '';
  technician = '';
  actualCost: number | null = null;
  completionPhoto = '';
  reason = '';
  mapFrame?: SafeResourceUrl;
  mapAssetId = '';

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      this.selected = params.get('id') ?? '';
      this.error = '';
      this.draft = {};
      if (this.pageKey === 'new-inspection') this.draft['asset'] = params.get('asset') ?? '';
      if (this.pageKey === 'create-work-order') this.draft['inspection'] = params.get('inspection') ?? '';
      if (this.pageKey === 'create-user') this.draft['status'] = 'Active';
      if (this.record) this.draft = { ...this.record };
    });
  }

  get record(): Entry | undefined {
    if (!this.page.collection) return undefined;
    return this.store.find(this.page.collection, this.pageKey === 'my-profile' ? this.store.currentUser() : this.selected);
  }

  get rows(): Entry[] {
    const query = this.filter.trim().toLowerCase();
    return this.store.rows(this.page.collection ?? 'assets').filter(row =>
      (this.pageKey !== 'my-work-orders' || row['technician'] === this.store.currentUser()) &&
      Object.values(row).some(value => value.toLowerCase().includes(query))
    );
  }

  get assets(): Entry[] { return this.store.rows('assets'); }
  get orders(): Entry[] { return this.store.rows('orders'); }
  get recentOrders(): Entry[] { return this.orders.slice(0, 5); }
  get matchingTechnicians(): Entry[] {
    const asset = this.store.find('assets', this.record?.['asset'] ?? '');
    return this.store.rows('users').filter(user =>
      user['role'] === 'Technician' && user['status'] === 'Active' && user['specialty'] === asset?.['type']
    );
  }
  get detailKeys(): string[] {
    return this.page.collection === 'orders'
      ? ['id', 'asset', 'inspection', 'priority', 'technician', 'actualCost', 'reason', 'notes', 'status']
      : ['id', 'type', 'district', 'condition', 'latitude', 'longitude', 'notes', 'status'];
  }

  options(field: Field): { label: string; value: string }[] {
    if (!field.source) return (field.options ?? []).map(value => ({ label: value, value }));
    return this.store.rows(field.source).map(row => ({
      label: row['name'] || row['asset'] + ' · ' + row.id,
      value: field.source === 'types' || field.source === 'districts' ? row['name'] : row.id,
    }));
  }

  display(row: Entry, key: string): string {
    const value = row[key];
    if (key === 'technician' || key === 'actor') return this.store.find('users', value)?.['name'] ?? value ?? '—';
    if (key === 'date' && value) return new Date(value).toLocaleString();
    if (key === 'status' && value === 'UnderMaintenance') return 'Under maintenance';
    if (key === 'status' && value === 'InProgress') return 'In progress';
    return value || '—';
  }

  pagesTitle(key: string): string { return pages[key].title; }

  hasInspections(id: string): boolean {
    return this.store.rows('inspections').some(row => row['asset'] === id);
  }

  label(key: string): string {
    if (key === 'id') return 'ID';
    if (key === 'actualCost') return 'Actual cost';
    return key[0].toUpperCase() + key.slice(1);
  }

  signIn(): void {
    if (!this.selected || this.store.find('users', this.selected)?.['status'] !== 'Active') return;
    this.store.selectUser(this.selected);
    void this.router.navigate(['/dashboard']);
  }

  save(): void {
    const collection = this.page.collection;
    if (!collection) return;
    this.error = '';
    this.message = '';
    const values = Object.fromEntries(Object.entries(this.draft).map(([key, value]) => [key, String(value ?? '').trim()]));
    if (this.page.fields?.some(field => !field.optional && !values[field.key])) {
      this.error = 'Complete all required fields.';
      return;
    }
    if (this.page.fields?.some(field => {
      if (field.type !== 'number') return false;
      const value = Number(values[field.key]);
      return !Number.isFinite(value) || value < (field.min ?? -Infinity)
        || value > (field.max ?? Infinity) || (field.key === 'condition' && !Number.isInteger(value));
    })) {
      this.error = 'Enter valid coordinates and a whole-number condition from 1 to 5.';
      return;
    }
    if (collection === 'users' && this.store.rows('users').some(row => row.id !== this.record?.id && row['email'].toLowerCase() === values['email'].toLowerCase())) {
      this.error = 'That email is already in use.';
      return;
    }
    if (collection === 'orders') {
      const inspection = this.store.find('inspections', values['inspection']);
      const asset = this.store.find('assets', inspection?.['asset'] ?? '');
      if (!asset || asset['status'] !== 'Active') {
        this.error = 'Choose an inspection for an active asset without an open work order.';
        return;
      }
      const order = this.store.save('orders', { ...values, asset: asset.id, status: 'Open' },
        undefined, { id: asset.id, status: 'UnderMaintenance' });
      void this.router.navigate(['/work-order-details'], { queryParams: { id: order.id } });
      return;
    }
    if (collection === 'assets' && !this.record) values['status'] = 'Active';
    if (collection === 'reports') values['status'] = 'New';
    if (collection === 'inspections') {
      const asset = this.store.find('assets', values['asset']);
      if (!asset || asset['status'] === 'Removed') {
        this.error = 'Choose an asset that is still in service.';
        return;
      }
      const inspection = this.store.save('inspections', values,
        undefined, { id: asset.id, condition: values['condition'] });
      void this.router.navigate(['/create-work-order'], { queryParams: { inspection: inspection.id } });
      return;
    }
    this.store.save(collection, values, this.record?.id);
    if (this.page.back) void this.router.navigate(['/' + this.page.back]);
    this.message = collection === 'reports' ? 'Your report was submitted in this demo.' : 'Changes saved.';
    if (collection === 'reports') this.draft = {};
  }

  addSetting(value: string): boolean {
    const collection = this.page.collection;
    const name = value.trim();
    if (!collection || !name) return false;
    if (this.store.rows(collection).some(row => row['name'].toLowerCase() === name.toLowerCase())) {
      this.error = 'This name already exists.';
      return false;
    }
    this.store.save(collection, { name });
    this.error = '';
    return true;
  }

  updateStatus(row: Entry, status: string): void {
    if (this.page.collection) this.store.save(this.page.collection, { status }, row.id);
  }

  transition(next: string): void {
    const order = this.record;
    if (!order) return;
    const status = order['status'];
    const allowed: Record<string, string[]> = {
      Open: ['Assigned', 'Cancelled'], Assigned: ['InProgress', 'Cancelled'],
      InProgress: ['Completed'], Completed: ['Verified', 'Assigned'],
    };
    if (!allowed[status]?.includes(next)) return;
    const actor = this.store.find('users', this.store.currentUser());
    const admin = actor?.['role'] === 'Administrator';
    const inspector = actor?.['role'] === 'Inspector';
    const assignee = actor?.id === order['technician'] && actor?.['role'] === 'Technician';
    this.error = '';
    if ((next === 'Cancelled' && !admin) ||
        (next === 'Assigned' && !(admin || (status === 'Completed' && inspector))) ||
        (next === 'Verified' && !(admin || inspector)) ||
        (['InProgress', 'Completed'].includes(next) && !assignee)) {
      this.error = 'Switch to an authorized demo account for this action.';
      return;
    }
    const changes: Record<string, string> = { status: next };
    if (next === 'Assigned' && status === 'Open') {
      if (!this.matchingTechnicians.some(user => user.id === this.technician)) {
        this.error = 'Choose a technician with a matching specialty.';
        return;
      }
      changes['technician'] = this.technician;
    }
    if (next === 'Assigned' && status === 'Completed') {
      if (!this.reason.trim()) { this.error = 'Enter the reason for reopening.'; return; }
      changes['reason'] = this.reason.trim();
    }
    if (next === 'Completed') {
      if (this.actualCost === null || !Number.isFinite(this.actualCost) || this.actualCost < 0 || !this.completionPhoto) {
        this.error = 'Enter a non-negative actual cost and attach an after photo.';
        return;
      }
      changes['actualCost'] = String(this.actualCost);
      changes['photo'] = this.completionPhoto;
    }
    let assetUpdate: Entry | undefined;
    if (next === 'Verified' || next === 'Cancelled') {
      assetUpdate = { id: order['asset'], status: 'Active' };
      if (next === 'Verified') assetUpdate['condition'] = '5';
    }
    this.store.save('orders', changes, order.id, assetUpdate);
    this.message = 'Work order updated.';
  }

  retire(row: Entry): void {
    if (row['status'] !== 'Active') return;
    if (this.store.find('users', this.store.currentUser())?.['role'] !== 'Administrator') {
      this.error = 'Only an administrator can retire an asset.';
      return;
    }
    this.updateStatus(row, 'Removed');
  }

  async photo(event: Event): Promise<void> {
    const file = (event.target as HTMLInputElement).files?.[0];
    this.completionPhoto = '';
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 750_000) {
      this.error = 'Choose a JPG, PNG or WebP photo under 750 KB.';
      return;
    }
    const reader = new FileReader();
    reader.onload = () => { this.completionPhoto = String(reader.result); this.error = ''; };
    reader.readAsDataURL(file);
  }

  async generateLabel(id: string): Promise<void> {
    this.labelId = id;
    this.qr = '';
    if (id) {
      const label = await QRCode.toDataURL(id, { width: 240, margin: 2 });
      if (this.labelId === id) this.qr = label;
    }
  }

  async readQr(event: Event): Promise<void> {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.error = '';
    try {
      if (file.size > 10_000_000) throw new Error();
      const bitmap = await createImageBitmap(file);
      try {
        const scale = Math.min(1, 1600 / Math.max(bitmap.width, bitmap.height));
        const canvas = document.createElement('canvas');
        canvas.width = Math.max(1, Math.round(bitmap.width * scale));
        canvas.height = Math.max(1, Math.round(bitmap.height * scale));
        const context = canvas.getContext('2d');
        if (!context) throw new Error();
        context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
        const pixels = context.getImageData(0, 0, canvas.width, canvas.height);
        const result = jsQR(pixels.data, pixels.width, pixels.height);
        if (!result) throw new Error();
        this.scanId = result.data;
        this.openScan();
      } finally {
        bitmap.close();
      }
    } catch {
      this.error = 'Could not read a QR code. Choose a clear image under 10 MB or enter the asset ID.';
    }
  }

  openScan(): void {
    const id = this.scanId.trim().toUpperCase();
    if (!this.store.find('assets', id)) { this.error = 'No asset matches that ID.'; return; }
    void this.router.navigate(['/scan-result'], { queryParams: { id } });
  }

  mapUrl(row: Entry): string {
    const latitude = encodeURIComponent(row['latitude']);
    const longitude = encodeURIComponent(row['longitude']);
    return 'https://www.openstreetmap.org/?mlat=' + latitude + '&mlon=' + longitude + '#map=17/' + latitude + '/' + longitude;
  }

  showMap(row: Entry): void {
    const latitude = Number(row['latitude']);
    const longitude = Number(row['longitude']);
    const bounds = [Math.max(-180, longitude - .008), Math.max(-85, latitude - .006),
      Math.min(180, longitude + .008), Math.min(85, latitude + .006)];
    const params = new URLSearchParams({ bbox: bounds.join(','), layer: 'mapnik', marker: latitude + ',' + longitude });
    this.mapFrame = this.sanitizer.bypassSecurityTrustResourceUrl('https://www.openstreetmap.org/export/embed.html?' + params.toString());
    this.mapAssetId = row.id;
  }

  total(status: string): number { return this.orders.filter(row => row['status'] === status).length; }
  print(): void { window.print(); }

  exportCsv(): void {
    const keys = ['id', 'name', 'asset', 'status', 'priority', 'actualCost'];
    const escape = (value: string) => '"' + (/^\s*[=+\-@\t\r]/.test(value) ? "'" : '') + value.replaceAll('"', '""') + '"';
    const csv = [keys.join(','), ...this.orders.map(row => keys.map(key => escape(row[key] ?? '')).join(','))].join('\r\n');
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'cityassets-maintenance.csv';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
}
