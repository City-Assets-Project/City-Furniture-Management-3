import { Component, effect, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { Asset, AssetInput } from '../../../core/api/models';
import { MaintenanceApi } from '../../../shared/maintenance/maintenance-api';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { LocationMapComponent } from '../../../shared/ui/location-map.component';

/** The asset fields, used by Register asset and Edit asset. The page that owns it saves. */
@Component({ selector: 'app-asset-form', standalone: true, imports: [ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent, LocationMapComponent], templateUrl: './asset-form.component.html' })
export class AssetFormComponent {
  private readonly api = inject(CityApi);
  private readonly uploads = inject(MaintenanceApi);
  readonly asset = input<Asset | null>(null);
  readonly busy = input(false);
  readonly error = input('');
  readonly saved = output<AssetInput>();
  readonly options = new Loader(async () => {
    const [types, districts] = await Promise.all([this.api.assetTypes(), this.api.districts()]);
    return { types, districts };
  });
  readonly form = inject(FormBuilder).group({
    assetTypeId: [null as number | null, Validators.required],
    districtId: [null as number | null, Validators.required],
    street: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/\S/)]],
    latitude: [null as number | null, [Validators.required, Validators.min(-90), Validators.max(90)]],
    longitude: [null as number | null, [Validators.required, Validators.min(-180), Validators.max(180)]],
    installDate: [new Date().toLocaleDateString('en-CA'), Validators.required],
  });
  photoUrl: string | null = null;
  uploading = false;
  photoError = '';

  constructor() {
    void this.options.load();
    effect(() => {
      const asset = this.asset();
      if (!asset) return;
      this.form.reset({ ...asset, installDate: asset.installDate.slice(0, 10) });
      // The code is built from the type prefix, so the API refuses a different type.
      this.form.controls.assetTypeId.disable();
      this.photoUrl = asset.photoUrl;
    });
  }

  async upload(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file || this.uploading) return;
    this.uploading = true;
    this.photoError = '';
    try { this.photoUrl = await this.uploads.upload(file); }
    catch (error) { this.photoError = describeError(error); }
    finally { this.uploading = false; input.value = ''; }
  }

  submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy() || this.uploading) return;
    const value = this.form.getRawValue();
    this.saved.emit({
      assetTypeId: value.assetTypeId!, districtId: value.districtId!, street: value.street!.trim(),
      latitude: value.latitude!, longitude: value.longitude!, installDate: `${value.installDate}T00:00:00Z`, photoUrl: this.photoUrl,
    });
  }
}
