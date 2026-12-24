import { Component, Input, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi, Query } from '../../core/api/city-api';
import { LabelPipe } from '../ui/label.pipe';
import { ListPage } from '../ui/list-page';
import { LoadStateComponent } from '../ui/load-state.component';
import { Loader } from '../ui/loader';
import { PagerComponent } from '../ui/pager.component';
import { MaintenanceApi } from './maintenance-api';
import { WorkOrder, Page, PRIORITIES, STATUSES } from './maintenance-models';

@Component({ standalone: true, selector: 'app-work-order-list-panel', imports: [DatePipe, ReactiveFormsModule, RouterLink, LabelPipe, LoadStateComponent, PagerComponent],
  host: { class: 'stack' }, templateUrl: './work-order-list-panel.component.html' })
export class WorkOrderListPanelComponent extends ListPage<WorkOrder> {
  @Input() mine = false;
  private readonly api = inject(MaintenanceApi);
  private readonly city = inject(CityApi);
  readonly statuses = STATUSES; readonly priorities = PRIORITIES;
  readonly districts = new Loader(() => this.city.districts());
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ search: '', status: '', priority: '', overdue: '', districtId: '' });
  constructor() { super(); void this.districts.load(); }
  protected fetch({ status, ...query }: Query): Promise<Page<WorkOrder>> {
    // "All open" is every order that is not verified or cancelled, the same count as on the dashboard.
    return this.api.orders(this.mine, { ...query, ...(status === 'AllOpen' ? { openOnly: true } : { status }) });
  }
}
