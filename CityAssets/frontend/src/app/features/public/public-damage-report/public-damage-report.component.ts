import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Loader } from '../../../shared/ui/loader';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { LocationMapComponent } from '../../../shared/ui/location-map.component';

@Component({
  selector: 'app-public-damage-report',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent, LocationMapComponent],
  templateUrl: './public-damage-report.component.html',
})
export class PublicDamageReportComponent {
  private readonly api = inject(CityApi);
  private readonly route = inject(ActivatedRoute);
  readonly code = this.route.snapshot.paramMap.get('code');
  readonly asset = new Loader(() => this.api.reportAsset(this.code!));
  readonly form = inject(FormBuilder).nonNullable.group({
    description: ['', [Validators.required, Validators.maxLength(500), Validators.pattern(/\S/)]],
    latitude: [null as number | null, [Validators.min(-90), Validators.max(90)]],
    longitude: [null as number | null, [Validators.min(-180), Validators.max(180)]],
  });
  photo: File | null = null;
  busy = false;
  error = '';
  receipt: number | null = null;

  constructor() { if (this.code) void this.asset.load(); }

  choosePhoto(event: Event): void {
    this.photo = (event.target as HTMLInputElement).files?.[0] ?? null;
  }

  async submit(): Promise<void> {
    if (this.busy || (this.code && !this.asset.data())) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    const { description, latitude, longitude } = this.form.getRawValue();
    if (!this.code && (latitude === null || longitude === null)) {
      this.error = 'Choose a location on the map.';
      return;
    }
    if (!this.photo || this.photo.size > 5 * 1024 * 1024) {
      this.error = 'Choose a JPEG or PNG up to 5 MB.';
      return;
    }
    const report = new FormData();
    report.append('description', description.trim());
    report.append('photo', this.photo);
    if (this.code) report.append('assetCode', this.code);
    if (latitude !== null) report.append('latitude', String(latitude));
    if (longitude !== null) report.append('longitude', String(longitude));
    this.busy = true;
    this.error = '';
    try { this.receipt = (await this.api.submitReport(report)).id; }
    catch (error) { this.error = describeError(error); }
    finally { this.busy = false; }
  }
}
