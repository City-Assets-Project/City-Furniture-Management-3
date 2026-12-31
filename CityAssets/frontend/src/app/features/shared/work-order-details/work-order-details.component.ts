import { Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { distinctUntilChanged, map } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { WorkOrder, EligibleTechnician } from '../../../shared/maintenance/maintenance-models';
import { availableActions } from '../../../shared/maintenance/maintenance-rules';
import { Confirm } from '../../../shared/ui/confirm';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { LabelPipe } from '../../../shared/ui/label.pipe';

const DONE: Record<string, string> = {
  assign: 'The technician is assigned and notified.', start: 'The repair is started.', complete: 'The repair is complete and waits for verification.',
  verify: 'The repair is verified and the asset is active again.', reopen: 'The order is back with the technician.', cancel: 'The work order is cancelled and the asset is active again.',
};

@Component({ standalone: true, selector: 'app-work-order-details', imports: [DatePipe, DecimalPipe, ReactiveFormsModule, RouterLink, FieldErrorComponent, LabelPipe], templateUrl: './work-order-details.component.html' })
export class WorkOrderDetailsComponent {
  private readonly api = inject(MaintenanceApi); private readonly route = inject(ActivatedRoute); private readonly fb = inject(FormBuilder);
  private readonly confirm = inject(Confirm); private readonly flash = inject(Flash); readonly auth = inject(AuthService);
  readonly assignForm = this.fb.group({ technicianId: [null as number | null, Validators.required] });
  readonly completeForm = this.fb.group({ actualCost: [null as number | null, [Validators.required, Validators.min(0)]] });
  readonly reopenForm = this.fb.nonNullable.group({ reason: ['', [Validators.required, Validators.maxLength(1000), Validators.pattern(/\S/)]] });
  order: WorkOrder | null = null; technicians: EligibleTechnician[] = []; afterPhotoUrl: string | null = null;
  loading = false; busy = ''; uploading = false; error = '';
  private currentId = 0;

  constructor() {
    this.route.paramMap.pipe(map(params => Number(params.get('id'))), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(id => {
        this.currentId = id;
        this.order = null;
        this.technicians = [];
        this.resetForms();
        void this.load(id);
      });
  }

  get actions(): string[] {
    const user = this.auth.user();
    return this.order && user ? availableActions(user.role, this.order.status, this.order.assignedToId === user.id) : [];
  }
  can(action: string): boolean { return this.actions.includes(action); }
  get timeline(): { label: string; at: string | null }[] {
    const w = this.order!;
    return [{ label: 'Created', at: w.createdAt }, { label: 'Assigned', at: w.assignedAt }, { label: 'Started', at: w.startedAt }, { label: 'Completed', at: w.completedAt }, { label: 'Verified', at: w.verifiedAt }];
  }

  private async load(id: number): Promise<void> {
    this.loading = false;
    this.error = '';
    if (!Number.isInteger(id) || id < 1) { this.error = 'Choose a work order from the list.'; return; }
    this.loading = true;
    try {
      const order = await this.api.order(id);
      if (this.currentId !== id) return;
      this.order = order;
      await this.prepare(order);
    } catch (error) { if (this.currentId === id) this.error = describeError(error); }
    finally { if (this.currentId === id) this.loading = false; }
  }

  private async prepare(order: WorkOrder): Promise<void> {
    const technicians = this.can('assign') ? await this.api.technicians(order.id) : [];
    if (this.order === order) this.technicians = technicians;
  }

  private resetForms(): void {
    this.assignForm.reset();
    this.reopenForm.reset();
    this.completeForm.reset();
    this.afterPhotoUrl = null;
  }

  async transition(action: string, body: unknown = null): Promise<void> {
    if (!this.order || !this.can(action) || this.busy || this.uploading) return;
    const id = this.order.id;
    this.busy = action; this.error = '';
    try {
      const order = await this.api.transition(id, action, body);
      if (this.currentId !== id) return;
      this.order = order;
      this.resetForms();
      this.flash.show(DONE[action]);
      await this.prepare(order);
    } catch (error) { if (this.currentId === id) this.error = describeError(error); } finally { this.busy = ''; }
  }
  async assign(): Promise<void> { this.assignForm.markAllAsTouched(); if (this.assignForm.valid) await this.transition('assign', this.assignForm.getRawValue()); }
  async complete(): Promise<void> {
    this.completeForm.markAllAsTouched();
    if (this.completeForm.invalid) return;
    if (!this.afterPhotoUrl) { this.error = 'Add a photo of the finished repair.'; return; }
    await this.transition('complete', { actualCost: this.completeForm.controls.actualCost.value, afterPhotoUrl: this.afterPhotoUrl });
  }
  async reopen(): Promise<void> { this.reopenForm.markAllAsTouched(); if (this.reopenForm.valid) await this.transition('reopen', this.reopenForm.getRawValue()); }
  async cancel(): Promise<void> {
    const order = this.order;
    if (await this.confirm.ask({ title: 'Cancel this work order?', body: 'The repair stops, the asset is active again, and the order cannot be opened again.', action: 'Cancel work order', danger: true }) && this.order === order) await this.transition('cancel');
  }
  async upload(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement; const file = input.files?.[0];
    if (!file || this.busy || this.uploading) return;
    const id = this.currentId;
    this.uploading = true; this.error = ''; this.afterPhotoUrl = null;
    try {
      const photo = await this.api.upload(file);
      if (this.currentId === id) this.afterPhotoUrl = photo;
    } catch (error) { if (this.currentId === id) this.error = describeError(error); } finally { this.uploading = false; input.value = ''; }
  }
}
