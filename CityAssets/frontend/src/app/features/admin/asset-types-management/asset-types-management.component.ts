import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { AssetType } from '../../../core/api/models';
import { Confirm } from '../../../shared/ui/confirm';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

@Component({ selector: 'app-asset-types-management', standalone: true, imports: [DecimalPipe, ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent], templateUrl: './asset-types-management.component.html' })
export class AssetTypesManagementComponent {
  private readonly api = inject(CityApi);
  private readonly confirm = inject(Confirm);
  private readonly flash = inject(Flash);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  readonly list = new Loader(() => this.api.assetTypes());
  readonly icons = [
    { name: 'event_seat', label: 'Bench' },
    { name: 'delete', label: 'Bin' },
    { name: 'light', label: 'Streetlight' },
    { name: 'signpost', label: 'Sign' },
    { name: 'potted_plant', label: 'Planter' },
    { name: 'directions_bus', label: 'Bus shelter' },
    { name: 'location_on', label: 'General' },
  ];
  readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    prefix: ['', [Validators.required, Validators.pattern(/^[A-Za-z]{2,5}$/)]],
    iconName: ['', [Validators.required, Validators.pattern(/^[a-z0-9_]{1,50}$/)]],
  });
  editing: AssetType | null = null;
  busy = false;
  error = '';
  formError = '';
  customIcon = false;

  constructor() { void this.list.load(); }

  open(type: AssetType | null): void {
    this.editing = type;
    this.formError = '';
    this.customIcon = !!type && !this.icons.some(icon => icon.name === type.iconName);
    this.form.reset(type ? { name: type.name, prefix: type.prefix, iconName: type.iconName } : undefined);
    this.dialog().nativeElement.showModal();
  }
  close(): void { this.dialog().nativeElement.close(); }

  chooseIcon(name: string): void {
    this.form.controls.iconName.setValue(name);
    this.customIcon = false;
  }

  async save(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy) return;
    this.busy = true;
    this.formError = '';
    try {
      const saved = await this.api.saveAssetType(this.editing?.id ?? null, this.form.getRawValue());
      this.close();
      await this.list.load();
      this.flash.show(`${saved.name} is saved.`);
    } catch (error) { this.formError = describeError(error); } finally { this.busy = false; }
  }

  async remove(type: AssetType): Promise<void> {
    if (!(await this.confirm.ask({ title: `Delete ${type.name}?`, body: 'No asset uses this type. It cannot be restored.', action: 'Delete asset type', danger: true }))) return;
    this.error = '';
    try {
      await this.api.deleteAssetType(type.id);
      await this.list.load();
      this.flash.show(`${type.name} is deleted.`);
    } catch (error) { this.error = describeError(error); }
  }
}
