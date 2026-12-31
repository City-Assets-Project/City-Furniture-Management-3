import { Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CityApi, Query } from '../../../core/api/city-api';
import { AuditEntry } from '../../../core/api/models';
import { Page } from '../../../shared/maintenance/maintenance-models';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { PagerComponent } from '../../../shared/ui/pager.component';

@Component({ selector: 'app-audit-logs', standalone: true, imports: [DatePipe, ReactiveFormsModule, LabelPipe, LoadStateComponent, PagerComponent], templateUrl: './audit-logs.component.html' })
export class AuditLogsComponent extends ListPage<AuditEntry> {
  private readonly api = inject(CityApi);
  readonly records = ['User', 'Asset', 'AssetType', 'District', 'WorkOrder', 'CitizenReport'];
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ search: '', entityName: '', user: '', action: '', from: '', to: '' });
  protected fetch(query: Query): Promise<Page<AuditEntry>> { return this.api.auditLogs(query); }
}
