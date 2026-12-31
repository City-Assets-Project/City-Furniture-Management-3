import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { CurrentUser, Inspection, Page } from '../../shared/maintenance/maintenance-models';
import {
  AppNotification, Asset, AssetInput, AssetMarker, AssetType, AssetTypeInput, AuditEntry, CitizenReport,
  ConvertReportInput, Dashboard, District, MaintenanceReport, ReportAsset, Specialty, User, UserInput,
} from './models';

export type Query = Record<string, string | number | boolean | null | undefined>;

/** Empty filters are left out of the request. */
function toParams(query: Query): HttpParams {
  return Object.entries(query).reduce((params, [key, value]) =>
    value === '' || value === null || value === undefined ? params : params.set(key, value), new HttpParams());
}

/** Every endpoint used by the admin and shared pages. Inspections and work orders are in MaintenanceApi. */
@Injectable({ providedIn: 'root' })
export class CityApi {
  private readonly http = inject(HttpClient);
  private get<T>(path: string, query: Query = {}): Promise<T> {
    return firstValueFrom(this.http.get<T>(`/api${path}`, { params: toParams(query) }));
  }
  private send<T>(method: 'POST' | 'PUT' | 'PATCH' | 'DELETE', path: string, body: unknown = null): Promise<T> {
    return firstValueFrom(this.http.request<T>(method, `/api${path}`, { body }));
  }

  dashboard(): Promise<Dashboard> { return this.get('/dashboard'); }

  updateProfile(input: { fullName: string; phoneNumber: string }): Promise<CurrentUser> { return this.send('PUT', '/profile', input); }
  changePassword(input: { currentPassword: string; newPassword: string; confirmNewPassword: string }): Promise<void> { return this.send('PUT', '/profile/password', input); }

  users(query: Query): Promise<Page<User>> { return this.get('/users', query); }
  user(id: number): Promise<User> { return this.get(`/users/${id}`); }
  createUser(input: UserInput): Promise<User> { return this.send('POST', '/users', input); }
  changeRole(id: number, input: { role: string; districtId: number | null }): Promise<User> { return this.send('PUT', `/users/${id}/role`, input); }
  setActive(id: number, isActive: boolean): Promise<User> { return this.send('PUT', `/users/${id}/status`, { isActive }); }
  specialties(id: number): Promise<Specialty[]> { return this.get(`/users/${id}/specialties`); }
  setSpecialties(id: number, assetTypeIds: number[]): Promise<Specialty[]> { return this.send('PUT', `/users/${id}/specialties`, { assetTypeIds }); }

  assetTypes(): Promise<AssetType[]> { return this.get('/asset-types'); }
  saveAssetType(id: number | null, input: AssetTypeInput): Promise<AssetType> { return id ? this.send('PUT', `/asset-types/${id}`, input) : this.send('POST', '/asset-types', input); }
  deleteAssetType(id: number): Promise<void> { return this.send('DELETE', `/asset-types/${id}`); }
  districts(): Promise<District[]> { return this.get('/districts'); }
  saveDistrict(id: number | null, input: { name: string }): Promise<District> { return id ? this.send('PUT', `/districts/${id}`, input) : this.send('POST', '/districts', input); }
  deleteDistrict(id: number): Promise<void> { return this.send('DELETE', `/districts/${id}`); }

  assets(query: Query): Promise<Page<Asset>> { return this.get('/assets', query); }
  asset(id: number): Promise<Asset> { return this.get(`/assets/${id}`); }
  assetByCode(code: string): Promise<Asset> { return this.get(`/assets/scan/${encodeURIComponent(code)}`); }
  saveAsset(id: number | null, input: AssetInput): Promise<Asset> { return id ? this.send('PUT', `/assets/${id}`, input) : this.send('POST', '/assets', input); }
  retireAsset(id: number): Promise<Asset> { return this.send('POST', `/assets/${id}/retire`); }
  assetMarkers(query: Query): Promise<AssetMarker[]> { return this.get('/assets/map', query); }
  assetLabels(ids: number[]): Promise<Blob> {
    const params = ids.reduce((all, id) => all.append('ids', id), new HttpParams());
    return firstValueFrom(this.http.get('/api/assets/labels', { params, responseType: 'blob' }));
  }
  inspectionHistory(assetId: number): Promise<Inspection[]> { return this.get(`/inspections/asset/${assetId}`); }

  notifications(query: Query): Promise<Page<AppNotification>> { return this.get('/notifications', query); }
  unreadCount(): Promise<{ count: number }> { return this.get('/notifications/unread-count'); }
  markRead(id: number): Promise<void> { return this.send('PATCH', `/notifications/${id}/read`); }
  markAllRead(): Promise<void> { return this.send('PATCH', '/notifications/read-all'); }

  maintenanceReport(query: Query): Promise<MaintenanceReport> { return this.get('/reports/maintenance', query); }
  workOrdersCsv(query: Query): Promise<Blob> { return firstValueFrom(this.http.get('/api/reports/work-orders.csv', { params: toParams(query), responseType: 'blob' })); }
  workOrdersPdf(query: Query): Promise<Blob> { return firstValueFrom(this.http.get('/api/reports/work-orders.pdf', { params: toParams(query), responseType: 'blob' })); }
  auditLogs(query: Query): Promise<Page<AuditEntry>> { return this.get('/audit-logs', query); }

  citizenReports(query: Query): Promise<Page<CitizenReport>> { return this.get('/citizen-reports', query); }
  reportAsset(code: string): Promise<ReportAsset> { return this.get(`/citizen-reports/public/assets/${encodeURIComponent(code)}`); }
  submitReport(report: FormData): Promise<{ id: number }> { return this.send('POST', '/citizen-reports/public', report); }
  convertReport(id: number, input: ConvertReportInput): Promise<CitizenReport> { return this.send('POST', `/citizen-reports/${id}/convert`, input); }
  dismissReport(id: number): Promise<CitizenReport> { return this.send('PATCH', `/citizen-reports/${id}/dismiss`); }
}
