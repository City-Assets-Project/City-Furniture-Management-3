import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { InspectionAsset, Inspection, InspectionInput, OrderInput,
  WorkOrder, Page, MapPoint, EligibleTechnician } from './maintenance-models';

export { describeError } from '../../core/api/api-error';

/** Inspections and work orders. The JWT is added by core/auth/auth.interceptor.ts. */
@Injectable({ providedIn: 'root' })
export class MaintenanceApi {
  private readonly http = inject(HttpClient);
  private get<T>(path: string, params?: HttpParams): Promise<T> {
    return firstValueFrom(this.http.get<T>(`/api${path}`, { params }));
  }
  private post<T>(path: string, body: unknown): Promise<T> {
    return firstValueFrom(this.http.post<T>(`/api${path}`, body));
  }
  asset(id: number): Promise<InspectionAsset> { return this.get(`/inspections/assets/${id}`); }
  scan(code: string): Promise<InspectionAsset> { return this.get(`/inspections/scan/${encodeURIComponent(code)}`); }
  createInspection(request: InspectionInput): Promise<Inspection> { return this.post('/inspections', request); }
  inspection(id: number): Promise<Inspection> { return this.get(`/inspections/${id}`); }
  eligibleInspections(): Promise<Inspection[]> { return this.get('/inspections/eligible'); }
  async upload(file: File): Promise<string> {
    if (file.size > 5 * 1024 * 1024) throw new Error('The image is larger than 5 MB.');
    const data = new FormData(); data.append('file', file);
    return (await this.post<{photoUrl: string}>('/inspections/photos', data)).photoUrl;
  }
  orders(mine: boolean, filters: Record<string, string | number | boolean | null | undefined>): Promise<Page<WorkOrder>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) if (value !== '' && value !== null && value !== undefined) params = params.set(key, value);
    return this.get(mine ? '/work-orders/my' : '/work-orders', params);
  }
  order(id: number): Promise<WorkOrder> { return this.get(`/work-orders/${id}`); }
  myMap(): Promise<MapPoint[]> { return this.get('/work-orders/my/map'); }
  createOrder(request: OrderInput): Promise<WorkOrder> { return this.post('/work-orders', request); }
  technicians(id: number): Promise<EligibleTechnician[]> { return this.get(`/work-orders/${id}/eligible-technicians`); }
  transition(id: number, action: string, body: unknown = null): Promise<WorkOrder> {
    return firstValueFrom(this.http.patch<WorkOrder>(`/api/work-orders/${id}/${action}`, body));
  }
}
