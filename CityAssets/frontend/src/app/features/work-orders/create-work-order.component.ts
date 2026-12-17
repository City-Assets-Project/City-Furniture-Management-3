import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from '../maintenance-shared/maintenance-api';
import { MaintenanceAuth } from '../maintenance-shared/maintenance-auth';
import { Inspection, PRIORITIES } from '../maintenance-shared/maintenance-models';
import { localDateTime } from '../maintenance-shared/maintenance-rules';

@Component({ standalone: true, selector: 'app-create-work-order', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['../maintenance-shared/maintenance.css'], template: `
  <section class="card maintenance"><p class="tag">MAINTENANCE · FR-17</p><h1>Create work order</h1>
    <p class="subtle">{{auth.user()?.fullName}} · {{auth.user()?.role}} · <a routerLink="/maintenance-access">Switch account</a></p>
    <p>Choose an eligible inspection rated 1 or 2. Only one non-final order is allowed per asset.</p>
    <p class="error" role="alert" *ngIf="error">{{error}}</p><p *ngIf="loading">Loading inspections…</p>
    <div *ngIf="!loading && !inspections.length" class="notice">There are no eligible inspections. <a routerLink="/new-inspection">Record an inspection first.</a></div>
    <form *ngIf="inspections.length" class="form-grid" [formGroup]="form" (ngSubmit)="submit()">
      <label>Damaged inspection<select formControlName="inspectionId"><option [ngValue]="0">Choose inspection</option><option *ngFor="let i of inspections" [ngValue]="i.id">#{{i.id}} — {{i.assetCode}} · {{i.conditionRating}}/5</option></select></label>
      <ng-container *ngIf="selected as i"><div class="notice">{{i.assetCode}} · {{i.inspectorName}} · {{i.inspectedAt | date:'medium'}}<p>{{i.notes}}</p><img *ngIf="i.photoUrl" class="photo" [src]="i.photoUrl" alt="Before repair"></div></ng-container>
      <label>Title<input formControlName="title" maxlength="200"></label><label>Description<textarea formControlName="description" maxlength="2000"></textarea></label>
      <label>Priority<select formControlName="priority"><option *ngFor="let p of priorities" [value]="p">{{p}}</option></select></label>
      <label>Due date and time (local)<input type="datetime-local" formControlName="dueDate"></label>
      <button class="primary" [disabled]="busy || form.invalid">{{busy ? 'Creating…' : 'Create work order'}}</button>
    </form><div class="actions"><a class="button" routerLink="/work-orders-list">Back to orders</a><button (click)="load()" [disabled]="busy || loading">Refresh inspections</button></div>
  </section>` })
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
