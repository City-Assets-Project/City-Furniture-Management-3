import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { Inspection, PRIORITIES } from '../../../shared/maintenance/maintenance-models';
import { localDateTime } from '../../../shared/maintenance/maintenance-rules';

@Component({ standalone: true, selector: 'app-create-work-order', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['../../../shared/maintenance/maintenance.css'], templateUrl: './create-work-order.component.html' })
export class CreateWorkOrderComponent implements OnInit {
  private readonly api = inject(MaintenanceApi); private readonly router = inject(Router); private readonly route = inject(ActivatedRoute); readonly auth = inject(MaintenanceAuth);
  readonly priorities = PRIORITIES;
  readonly form = inject(FormBuilder).nonNullable.group({inspectionId:[0,[Validators.required,Validators.min(1)]],title:['',[Validators.required,Validators.maxLength(200)]],description:['',[Validators.required,Validators.maxLength(2000)]],priority:['Medium',Validators.required],dueDate:[localDateTime(),Validators.required]});
  inspections: Inspection[] = []; loading = false; busy = false; error = '';
  get selected(): Inspection | undefined { return this.inspections.find(i => i.id === this.form.controls.inspectionId.value); }
  ngOnInit(): void { void this.load(); }
  async load(): Promise<void> {
    this.loading = true; this.error = '';
    try { this.inspections = await this.api.eligibleInspections(); const requested = Number(this.route.snapshot.queryParamMap.get('inspectionId'));
      if (requested && this.inspections.some(i => i.id === requested)) this.form.controls.inspectionId.setValue(requested);
      else if (requested) this.error = 'The requested inspection is not eligible or does not belong to you.';
      if (!this.selected) this.form.controls.inspectionId.setValue(0);
    } catch(error) { this.error = describeError(error); } finally { this.loading = false; }
  }
  async submit(): Promise<void> {
    if (this.form.invalid || !this.selected || this.busy) return;
    const data = this.form.getRawValue(), due = new Date(data.dueDate);
    if (!Number.isFinite(due.getTime()) || due <= new Date()) { this.error = 'Select a due date in the future.'; return; }
    this.busy = true; this.error = '';
    try { const order = await this.api.createOrder({...data,title:data.title.trim(),description:data.description.trim(),dueDate:due.toISOString()});
      await this.router.navigate(['/work-orders',order.id]);
    } catch(error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
