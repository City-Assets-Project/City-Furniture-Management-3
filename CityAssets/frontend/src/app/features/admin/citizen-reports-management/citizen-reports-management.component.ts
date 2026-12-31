import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi, Query } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { AssetMarker, CitizenReport } from '../../../core/api/models';
import { Page, PRIORITIES } from '../../../shared/maintenance/maintenance-models';
import { localDateTime } from '../../../shared/maintenance/maintenance-rules';
import { Confirm } from '../../../shared/ui/confirm';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { LocationMapComponent } from '../../../shared/ui/location-map.component';
import { PagerComponent } from '../../../shared/ui/pager.component';

/** About 1 km around the reported place. */
const NEARBY = 0.01;

@Component({
  selector: 'app-citizen-reports-management', standalone: true, templateUrl: './citizen-reports-management.component.html',
  imports: [DatePipe, ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent, LocationMapComponent, PagerComponent],
})
export class CitizenReportsManagementComponent extends ListPage<CitizenReport> {
  private readonly api = inject(CityApi);
  private readonly confirm = inject(Confirm);
  private readonly flash = inject(Flash);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  readonly priorities = PRIORITIES;
  readonly filters = this.fb.nonNullable.group<Record<string, string>>({ status: 'New' });
  readonly reportViews = [
    { value: 'New', label: 'Needs review' },
    { value: 'Converted', label: 'Converted' },
    { value: 'Dismissed', label: 'Dismissed' },
    { value: '', label: 'All reports' },
  ];
  readonly form = this.fb.nonNullable.group({
    assetId: [null as number | null, Validators.required],
    title: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(/\S/)]],
    priority: ['Medium', Validators.required],
    dueDate: ['', Validators.required],
  });
  report: CitizenReport | null = null;
  preview: CitizenReport | null = null;
  nearby: AssetMarker[] | null = null;
  busy = false;
  error = '';
  formError = '';

  protected fetch(query: Query): Promise<Page<CitizenReport>> { return this.api.citizenReports(query); }

  showReports(status: string): void {
    this.filters.controls['status'].setValue(status);
    this.apply();
  }

  async open(report: CitizenReport): Promise<void> {
    this.report = report;
    this.nearby = null;
    this.formError = '';
    this.form.reset({ assetId: report.assetId, title: '', priority: 'Medium', dueDate: localDateTime() });
    this.dialog().nativeElement.showModal();
    if (report.assetId) return;
    try {
      const { latitude, longitude } = report;
      const found = await this.api.assetMarkers({ minLat: latitude - NEARBY, maxLat: latitude + NEARBY, minLng: longitude - NEARBY, maxLng: longitude + NEARBY });
      const distance = (item: AssetMarker) => (item.latitude - latitude) ** 2 + (item.longitude - longitude) ** 2;
      if (this.report === report) this.nearby = found.filter(item => item.status === 'Active').sort((a, b) => distance(a) - distance(b)).slice(0, 30);
    } catch (error) { this.formError = describeError(error); }
  }
  close(): void { this.dialog().nativeElement.close(); }

  async convert(): Promise<void> {
    this.form.markAllAsTouched();
    if (!this.report || this.form.invalid || this.busy) return;
    const value = this.form.getRawValue();
    const due = new Date(value.dueDate);
    if (due <= new Date()) { this.formError = 'Choose a due date in the future.'; return; }
    this.busy = true;
    this.formError = '';
    try {
      const converted = await this.api.convertReport(this.report.id, { ...value, dueDate: due.toISOString() });
      this.close();
      await this.router.navigate(['/work-orders', converted.workOrderId]);
      this.flash.show('The work order is created. Assign a technician next.');
    } catch (error) { this.formError = describeError(error); } finally { this.busy = false; }
  }

  async dismiss(report: CitizenReport): Promise<void> {
    if (!(await this.confirm.ask({ title: 'Dismiss this report?', body: 'No work order is created, and the report cannot be opened again.', action: 'Dismiss report', danger: true }))) return;
    this.error = '';
    try {
      await this.api.dismissReport(report.id);
      await this.list.load();
      this.flash.show('The report is dismissed.');
    } catch (error) { this.error = describeError(error); }
  }
}
