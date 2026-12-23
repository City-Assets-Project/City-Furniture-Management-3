import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { parseAssetCode } from '../../../shared/maintenance/maintenance-rules';
import { Inspection, InspectionAsset } from '../../../shared/maintenance/maintenance-models';

@Component({ standalone: true, selector: 'app-new-inspection', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['../../../shared/maintenance/maintenance.css'], templateUrl: './new-inspection.component.html' })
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
