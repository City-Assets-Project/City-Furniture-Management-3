import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../maintenance-shared/maintenance-api';
import { MaintenanceAuth } from '../maintenance-shared/maintenance-auth';
import { parseAssetCode } from '../maintenance-shared/maintenance-rules';
import { Inspection, InspectionAsset } from '../maintenance-shared/maintenance-models';

@Component({ standalone: true, selector: 'app-new-inspection', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['../maintenance-shared/maintenance.css'], template: `
  <section class="card maintenance"><p class="tag">FIELD INSPECTIONS · FR-15 / FR-16</p><h1>New inspection</h1>
    <p class="subtle">{{auth.user()?.fullName}} · {{auth.user()?.role}} · <a routerLink="/maintenance-access">Switch account</a></p>
    <div class="actions"><a class="button" routerLink="/qr-scanner">Scan QR</a></div>
    <form class="form-grid" [formGroup]="lookup" (ngSubmit)="loadAsset()"><label>Asset code or numeric ID<input formControlName="value" placeholder="BEN-000001"></label><button [disabled]="busy || uploading || lookup.invalid">Load asset</button></form>
    <p class="error" role="alert" *ngIf="error">{{error}}</p>
    <ng-container *ngIf="asset as a"><h2>{{a.code}} · {{a.assetType}}</h2><dl class="details"><div><dt>District</dt><dd>{{a.district}}</dd></div><div><dt>Street</dt><dd>{{a.street}}</dd></div><div><dt>Status</dt><dd>{{a.status}}</dd></div><div><dt>Previous rating</dt><dd>{{a.conditionRating ?? 'Not inspected'}}</dd></div></dl>
      <form class="form-grid" *ngIf="!result" [formGroup]="form" (ngSubmit)="submit()">
        <label>Condition rating<select formControlName="conditionRating"><option [ngValue]="5">5 — Excellent</option><option [ngValue]="4">4 — Good</option><option [ngValue]="3">3 — Fair</option><option [ngValue]="2">2 — Poor</option><option [ngValue]="1">1 — Broken</option></select></label>
        <label>Notes<textarea formControlName="notes" maxlength="2000" placeholder="Describe the condition"></textarea></label>
        <label>Photo {{form.controls.conditionRating.value <= 2 ? '(required)' : '(optional)'}}<input type="file" accept="image/jpeg,image/png" (change)="selectPhoto($event)" [disabled]="busy || uploading"></label>
        <p *ngIf="uploading">Uploading photo…</p><img class="photo" *ngIf="photoUrl" [src]="photoUrl" alt="Inspection photo"><button type="button" *ngIf="photoUrl" (click)="photoUrl = null" [disabled]="busy">Remove photo</button>
        <button class="primary" [disabled]="form.invalid || busy || uploading || (form.controls.conditionRating.value <= 2 && !photoUrl)">Save inspection</button>
      </form>
    </ng-container>
    <div *ngIf="result as r" class="success"><strong>Inspection #{{r.id}} saved.</strong><p>Rating {{r.conditionRating}} · {{r.inspectedAt | date:'medium'}}</p>
      <a class="button primary" *ngIf="r.canCreateWorkOrder" routerLink="/create-work-order" [queryParams]="{inspectionId:r.id}">Create work order</a>
      <p *ngIf="r.conditionRating <= 2 && !r.canCreateWorkOrder">An existing work order or the asset's status prevents a new order.</p><div class="actions"><button (click)="resetInspection()">Record another inspection</button><a class="button" routerLink="/qr-scanner">Scan another asset</a></div>
    </div><p *ngIf="busy" aria-live="polite">Working…</p>
  </section>` })
export class NewInspectionComponent implements OnInit {
  private readonly api = inject(MaintenanceApi); private readonly route = inject(ActivatedRoute); readonly auth = inject(MaintenanceAuth);
  private readonly fb = inject(FormBuilder);
  readonly lookup = this.fb.nonNullable.group({value: ['', Validators.required]});
  readonly form = this.fb.nonNullable.group({conditionRating: [5, [Validators.required, Validators.min(1), Validators.max(5)]], notes: ['', Validators.maxLength(2000)]});
  asset: InspectionAsset | null = null; result: Inspection | null = null; photoUrl: string | null = null;
  busy = false; uploading = false; error = '';
  ngOnInit(): void {
    const code = this.route.snapshot.queryParamMap.get('code'); const id = this.route.snapshot.queryParamMap.get('assetId');
    if (code || id) { this.lookup.controls.value.setValue(code || id!); void this.loadAsset(); }
  }
  async loadAsset(): Promise<void> {
    if (this.busy || this.uploading) return;
    const value = this.lookup.controls.value.value.trim(); this.error = ''; this.asset = null; this.resetInspection(); this.busy = true;
    try { if (/^\d+$/.test(value) && Number(value) > 0) this.asset = await this.api.asset(Number(value));
      else { const code = parseAssetCode(value); if (!code) throw new Error('Enter a valid asset code or ID.'); this.asset = await this.api.scan(code); }
    } catch(error) { this.error = describeError(error); } finally { this.busy = false; }
  }
  async selectPhoto(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement; const file = input.files?.[0]; if (!file || this.busy || this.uploading) return;
    this.uploading = true; this.error = ''; this.photoUrl = null;
    try { this.photoUrl = await this.api.upload(file); } catch(error) { this.error = describeError(error); }
    finally { this.uploading = false; input.value = ''; }
  }
  async submit(): Promise<void> {
    if (!this.asset || this.busy || this.uploading || this.form.invalid) return;
    this.error = ''; const data = this.form.getRawValue();
    if (data.conditionRating <= 2 && !this.photoUrl) { this.error = 'A photo is required for ratings 1 and 2.'; return; }
    this.busy = true;
    try { this.result = await this.api.createInspection({assetId: this.asset.id, ...data, photoUrl: this.photoUrl});
      this.asset = {...this.asset, conditionRating: this.result.conditionRating};
    } catch(error) { this.error = describeError(error); } finally { this.busy = false; }
  }
  resetInspection(): void { this.result = null; this.photoUrl = null; this.form.reset({conditionRating:5,notes:''}); }
}
