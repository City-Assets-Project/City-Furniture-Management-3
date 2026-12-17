import { Component, inject, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ZXingScannerModule } from '@zxing/ngx-scanner';
import { BarcodeFormat } from '@zxing/library';
import { BrowserQRCodeReader } from '@zxing/browser';
import { MaintenanceApi, describeError } from '../maintenance-shared/maintenance-api';
import { MaintenanceAuth } from '../maintenance-shared/maintenance-auth';
import { parseAssetCode } from '../maintenance-shared/maintenance-rules';
import { InspectionAsset } from '../maintenance-shared/maintenance-models';

@Component({ standalone: true, selector: 'app-qr-scanner',
  imports: [CommonModule, ReactiveFormsModule, RouterLink, ZXingScannerModule],
  styleUrls: ['../maintenance-shared/maintenance.css'], template: `
  <section class="card maintenance"><p class="tag">FIELD INSPECTIONS · FR-15</p><h1>Scan asset QR code</h1>
    <p class="subtle">{{auth.user()?.fullName}} · {{auth.user()?.role}} · <a routerLink="/maintenance-access">Switch account</a></p>
    <p>Point your camera at a CityAssets tag, or select a photo of the tag. A QR link is resolved to an asset without leaving this app.</p>
    <div class="actions"><button class="primary" (click)="toggleCamera()" [disabled]="busy">{{camera ? 'Stop camera' : 'Start camera'}}</button>
      <label *ngIf="devices.length">Camera<select [value]="device?.deviceId || ''" (change)="chooseCamera($event)"><option *ngFor="let item of devices" [value]="item.deviceId">{{item.label || 'Camera'}}</option></select></label></div>
    <div class="camera" *ngIf="camera"><zxing-scanner [formats]="formats" [enable]="camera" [device]="device!"
      (camerasFound)="found($event)" (camerasNotFound)="cameraUnavailable()" (permissionResponse)="permission($event)" (scanSuccess)="resolve($event)"></zxing-scanner></div>
    <p class="notice" *ngIf="camera">Allow camera access. Use HTTPS or localhost. If the camera is unavailable, use the image option.</p>
    <label>Scan from image<input type="file" accept="image/*" (change)="readImage($event)" [disabled]="busy"></label>
    <h2>Manual fallback</h2><form [formGroup]="form" (ngSubmit)="resolve(form.controls.code.value)" class="form-grid">
      <label>Asset code or QR link<input formControlName="code" placeholder="BEN-000001"></label><button [disabled]="form.invalid || busy">Find asset</button></form>
    <p *ngIf="busy" aria-live="polite">Reading tag…</p><p class="error" role="alert" *ngIf="error">{{error}}</p>
    <ng-container *ngIf="asset as a"><h2>{{a.code}} · {{a.assetType}}</h2><dl class="details"><div><dt>District</dt><dd>{{a.district}}</dd></div><div><dt>Street</dt><dd>{{a.street}}</dd></div><div><dt>Status</dt><dd>{{a.status}}</dd></div><div><dt>Condition</dt><dd>{{a.conditionRating ?? 'Not inspected'}}</dd></div></dl>
      <img *ngIf="a.photoUrl" class="photo" [src]="a.photoUrl" alt="Asset photo"><button class="primary" (click)="openInspection()">New inspection</button></ng-container>
  </section>` })
export class QrScannerComponent implements OnDestroy {
  private readonly api = inject(MaintenanceApi); private readonly router = inject(Router);
  readonly auth = inject(MaintenanceAuth);
  readonly form = inject(FormBuilder).nonNullable.group({ code: ['', Validators.required] });
  readonly formats = [BarcodeFormat.QR_CODE];
  camera = false; devices: MediaDeviceInfo[] = []; device?: MediaDeviceInfo;
  busy = false; error = ''; asset: InspectionAsset | null = null; private destroyed = false;
  toggleCamera(): void { this.error = ''; this.asset = null; this.camera = !this.camera; }
  found(devices: MediaDeviceInfo[]): void {
    this.devices = devices;
    if (!this.device || !devices.some(d => d.deviceId === this.device?.deviceId))
      this.device = devices.find(d => /back|rear|environment/i.test(d.label)) ?? devices[devices.length - 1];
  }
  chooseCamera(event: Event): void { this.device = this.devices.find(d => d.deviceId === (event.target as HTMLSelectElement).value); }
  permission(granted: boolean): void { if (!granted) this.cameraUnavailable(); }
  cameraUnavailable(): void { this.camera = false; this.error = 'Camera not available. Choose an image of the QR tag instead.'; }
  async resolve(raw: string): Promise<void> {
    if (this.busy || this.destroyed) return;
    this.camera = false; this.asset = null; this.error = '';
    const code = parseAssetCode(raw);
    if (!code) { this.error = 'This is not a valid CityAssets asset code or QR link.'; return; }
    this.busy = true;
    try { const asset = await this.api.scan(code); if (!this.destroyed) { this.asset = asset; this.form.controls.code.setValue(asset.code); await this.openInspection(); } }
    catch (error) { if (!this.destroyed) this.error = describeError(error); }
    finally { this.busy = false; }
  }
  async readImage(event: Event): Promise<void> {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file || this.busy) return;
    this.camera = false; this.error = ''; this.asset = null; this.busy = true;
    const url = URL.createObjectURL(file);
    let text: string | null = null;
    try { text = (await new BrowserQRCodeReader().decodeFromImageUrl(url)).getText(); }
    catch { this.error = 'No readable QR code was found in this image. Try a clearer photo.'; }
    finally { URL.revokeObjectURL(url); this.busy = false; (event.target as HTMLInputElement).value = ''; }
    if (text && !this.destroyed) await this.resolve(text);
  }
  async openInspection(): Promise<void> { if (this.asset) await this.router.navigate(['/new-inspection'], { queryParams: { assetId: this.asset.id } }); }
  ngOnDestroy(): void { this.destroyed = true; this.camera = false; }
}
