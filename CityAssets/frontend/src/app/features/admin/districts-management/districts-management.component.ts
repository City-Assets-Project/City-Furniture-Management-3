import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { District } from '../../../core/api/models';
import { Confirm } from '../../../shared/ui/confirm';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

@Component({ selector: 'app-districts-management', standalone: true, imports: [DecimalPipe, ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent], templateUrl: './districts-management.component.html' })
export class DistrictsManagementComponent {
  private readonly api = inject(CityApi);
  private readonly confirm = inject(Confirm);
  private readonly flash = inject(Flash);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  readonly list = new Loader(() => this.api.districts());
  readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
  });
  editing: District | null = null;
  busy = false;
  error = '';
  formError = '';

  constructor() { void this.list.load(); }

  open(district: District | null): void {
    this.editing = district;
    this.formError = '';
    this.form.reset(district ? { name: district.name } : undefined);
    this.dialog().nativeElement.showModal();
  }
  close(): void { this.dialog().nativeElement.close(); }

  async save(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy) return;
    this.busy = true;
    this.formError = '';
    try {
      const saved = await this.api.saveDistrict(this.editing?.id ?? null, this.form.getRawValue());
      this.close();
      await this.list.load();
      this.flash.show(`${saved.name} is saved.`);
    } catch (error) { this.formError = describeError(error); } finally { this.busy = false; }
  }

  async remove(district: District): Promise<void> {
    if (!(await this.confirm.ask({ title: `Delete ${district.name}?`, body: 'No asset and no user belongs to this district. It cannot be restored.', action: 'Delete district', danger: true }))) return;
    this.error = '';
    try {
      await this.api.deleteDistrict(district.id);
      await this.list.load();
      this.flash.show(`${district.name} is deleted.`);
    } catch (error) { this.error = describeError(error); }
  }
}
