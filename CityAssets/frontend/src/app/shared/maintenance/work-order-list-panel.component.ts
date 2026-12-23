import { Component, Input, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MaintenanceApi, describeError } from './maintenance-api';
import { WorkOrder, Page, PRIORITIES, STATUSES } from './maintenance-models';

@Component({ standalone: true, selector: 'app-work-order-list-panel', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['./maintenance.css'], templateUrl: './work-order-list-panel.component.html' })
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
