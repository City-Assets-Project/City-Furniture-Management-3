import { Component, Input, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from './maintenance-api';
import { WorkOrder, Page, PRIORITIES, STATUSES } from './maintenance-models';

@Component({ standalone: true, selector: 'app-work-order-list-panel', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['./maintenance.css'], template: `
  <form class="toolbar" [formGroup]="filters" (ngSubmit)="load(1)">
    <label>Search<input formControlName="search" placeholder="Title or asset code"></label>
    <label>Status<select formControlName="status"><option value="">All</option><option *ngFor="let s of statuses" [value]="s">{{s}}</option></select></label>
    <label>Priority<select formControlName="priority"><option value="">All</option><option *ngFor="let p of priorities" [value]="p">{{p}}</option></select></label>
    <label>Due date<select formControlName="overdue"><option value="">All</option><option value="true">Overdue</option><option value="false">Not overdue</option></select></label>
    <label>Asset ID<input type="number" min="1" formControlName="assetId"></label><button class="primary" [disabled]="loading">Filter</button>
    <button type="button" (click)="reset()" [disabled]="loading">Reset</button></form>
  <p *ngIf="loading" aria-live="polite">Loading work orders…</p><p class="error" role="alert" *ngIf="error">{{error}}</p>
  <ng-container *ngIf="page as p"><p class="subtle">{{p.totalCount}} result(s)</p><p *ngIf="!p.items.length" class="notice">No work orders match the filters.</p>
    <div class="table-wrap" *ngIf="p.items.length"><table><thead><tr><th>Order</th><th>Asset / district</th><th>Priority</th><th>Status</th><th>Assigned technician</th><th>Due date</th></tr></thead>
      <tbody><tr *ngFor="let w of p.items"><td><a [routerLink]="['/work-orders',w.id]">#{{w.id}} · {{w.title}}</a></td><td>{{w.assetCode}}<br>{{w.district}}</td><td><span class="priority">{{w.priority}}</span></td><td><span class="status">{{w.status}}</span> <span class="status overdue" *ngIf="w.isOverdue">Overdue</span></td><td>{{w.technicianName || 'Unassigned'}}</td><td>{{w.dueDate | date:'mediumDate'}}</td></tr></tbody></table></div>
    <div class="actions"><button (click)="load(p.page-1)" [disabled]="loading || p.page <= 1">Previous</button><span>Page {{p.page}} / {{p.totalPages || 1}}</span><button (click)="load(p.page+1)" [disabled]="loading || p.page >= p.totalPages">Next</button></div>
  </ng-container>` })
export class WorkOrderListPanelComponent implements OnInit {
  @Input() mine = false;
  private readonly api = inject(MaintenanceApi);
  readonly statuses = STATUSES; readonly priorities = PRIORITIES;
  readonly filters = inject(FormBuilder).nonNullable.group({search:[''],status:[''],priority:[''],overdue:[''],assetId:[null as number | null]});
  loading = false; error = ''; page: Page<WorkOrder> | null = null;
  ngOnInit(): void { void this.load(1); }
  async load(page: number): Promise<void> {
    if (this.loading || page < 1) return;
    this.loading = true; this.error = '';
    try { this.page = await this.api.orders(this.mine, {...this.filters.getRawValue(),page,pageSize:20}); }
    catch(error) { this.error = describeError(error); this.page = null; } finally { this.loading = false; }
  }
  reset(): void { this.filters.reset({search:'',status:'',priority:'',overdue:'',assetId:null}); void this.load(1); }
}
