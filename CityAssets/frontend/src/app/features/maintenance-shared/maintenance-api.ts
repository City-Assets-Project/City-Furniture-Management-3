import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { CurrentUser, LoginResponse, InspectionAsset, Inspection, InspectionInput, OrderInput,
  WorkOrder, Page, MapPoint, EligibleTechnician } from './maintenance-models';

/** Feature-local bridge until Person 1's common JWT interceptor is integrated. */
export const MAINTENANCE_TOKEN_KEY = 'cityassets.token';
@Injectable({ providedIn: 'root' })
export class MaintenanceApi {
  private readonly http = inject(HttpClient);
  token(): string | null { return sessionStorage.getItem(MAINTENANCE_TOKEN_KEY) ?? localStorage.getItem(MAINTENANCE_TOKEN_KEY); }
  setToken(value: string): void { sessionStorage.setItem(MAINTENANCE_TOKEN_KEY, value); localStorage.removeItem(MAINTENANCE_TOKEN_KEY); }
  clearToken(): void { sessionStorage.removeItem(MAINTENANCE_TOKEN_KEY); localStorage.removeItem(MAINTENANCE_TOKEN_KEY); }
  private headers(): HttpHeaders {
    const token = this.token();
    return token ? new HttpHeaders({ Authorization: `Bearer ${token}` }) : new HttpHeaders();
  }
  private get<T>(path: string, params?: HttpParams): Promise<T> {
    return firstValueFrom(this.http.get<T>(`/api${path}`, { headers: this.headers(), params }));
  }
  private post<T>(path: string, body: unknown): Promise<T> {
    return firstValueFrom(this.http.post<T>(`/api${path}`, body, { headers: this.headers() }));
  }
  login(email: string, password: string): Promise<LoginResponse> {
    return firstValueFrom(this.http.post<LoginResponse>('/api/auth/login', { email, password }));
  }
  me(): Promise<CurrentUser> { return this.get('/auth/me'); }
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
    return firstValueFrom(this.http.patch<WorkOrder>(`/api/work-orders/${id}/${action}`, body, { headers: this.headers() }));
  }
}
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'Cannot reach the API. Check that it is running on port 5050.';
    if (error.status === 401) return 'Your session has expired. Sign in again.';
    if (error.status === 403) return 'Your account does not have permission for this action.';
    const body = error.error;
    if (body?.errors) return Object.values(body.errors).flat().join(' ');
    return body?.detail || body?.title || `Request failed (${error.status}).`;
  }
  return error instanceof Error ? error.message : 'An unexpected error occurred.';
}
