import { Component, inject, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ZXingScannerModule } from '@zxing/ngx-scanner';
import { BarcodeFormat } from '@zxing/library';
import { BrowserQRCodeReader } from '@zxing/browser';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { parseAssetCode } from '../../../shared/maintenance/maintenance-rules';
import { InspectionAsset } from '../../../shared/maintenance/maintenance-models';

@Component({ standalone: true, selector: 'app-qr-scanner',
  imports: [CommonModule, ReactiveFormsModule, RouterLink, ZXingScannerModule],
  styleUrls: ['../../../shared/maintenance/maintenance.css'], templateUrl: './qr-scanner.component.html' })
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
