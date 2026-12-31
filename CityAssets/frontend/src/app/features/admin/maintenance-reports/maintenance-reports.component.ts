import { Component, inject } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { download, readBlobError } from '../../../shared/ui/download';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

@Component({ selector: 'app-maintenance-reports', standalone: true, imports: [DatePipe, DecimalPipe, ReactiveFormsModule, LabelPipe, LoadStateComponent], templateUrl: './maintenance-reports.component.html' })
export class MaintenanceReportsComponent {
  private readonly api = inject(CityApi);
  readonly period = inject(FormBuilder).nonNullable.group({ from: '', to: '' });
  readonly report = new Loader(async () => {
    const data = await this.api.maintenanceReport(this.period.getRawValue());
    this.period.setValue({ from: data.from, to: data.to });
    const share = <T extends { orders: number }>(rows: T[]) => {
      const most = Math.max(1, ...rows.map(row => row.orders));
      return rows.map(row => ({ ...row, share: (row.orders / most) * 100 }));
    };
    return {
      ...data, counts: [{ title: 'By status', rows: share(data.byStatus) }, { title: 'By priority', rows: share(data.byPriority) }],
      groups: [{ title: 'Districts', column: 'District', rows: data.byDistrict }, { title: 'Asset types', column: 'Asset type', rows: data.byAssetType }, { title: 'Technicians', column: 'Technician', rows: data.byTechnician }],
      months: share(data.byMonth.map(row => ({ ...row, first: new Date(row.year, row.month - 1, 1) }))),
    };
  });
  exporting: 'pdf' | 'csv' | null = null;
  error = '';

  constructor() { void this.report.load(); }

  async exportReport(format: 'pdf' | 'csv'): Promise<void> {
    const report = this.report.data();
    if (!report || this.exporting) return;
    this.exporting = format;
    this.error = '';
    // The period of the numbers on screen, even if the date fields were changed since.
    const period = { from: report.from, to: report.to };
    try {
      const file = format === 'pdf' ? await this.api.workOrdersPdf(period) : await this.api.workOrdersCsv(period);
      download(file, `work-orders-${report.from}-to-${report.to}.${format}`);
    } catch (error) { this.error = describeError(await readBlobError(error)); } finally { this.exporting = null; }
  }
}
