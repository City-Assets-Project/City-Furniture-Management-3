import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface Asset {
  id: number;
  code: string;
  assetTypeId: number;
  assetTypeName: string;
  assetTypeIconName: string;
  districtId: number;
  districtName: string;
  street: string;
  latitude: number;
  longitude: number;
  installDate: string;
  photoUrl: string | null;
  conditionRating: number | null;
  status: string;
  lastInspectedAt: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface AssetListQuery {
  search?: string;
  assetTypeId?: number | null;
  districtId?: number | null;
  status?: string;
  condition?: string;
  sortBy?: 'code' | 'lastInspected';
  sortDir?: 'asc' | 'desc';
  page?: number;
  pageSize?: number;
}

export type ConditionGroup = 'good' | 'fair' | 'poor' | 'none';

export interface AssetMarker {
  id: number;
  code: string;
  assetTypeName: string;
  assetTypeIconName: string;
  street: string;
  latitude: number;
  longitude: number;
  conditionRating: number | null;
  condition: ConditionGroup;
  status: string;
}

export interface AssetMapQuery {
  minLat: number;
  maxLat: number;
  minLng: number;
  maxLng: number;
  assetTypeId?: number | null;
  districtId?: number | null;
  condition?: string;
}

export interface AssetRequest {
  assetTypeId: number;
  districtId: number;
  street: string;
  latitude: number;
  longitude: number;
  installDate: string;
  photoUrl: string | null;
}

/** FR-10 to FR-14 and the QR tags: every call to the assets API. */
@Injectable({ providedIn: 'root' })
export class AssetsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/assets';

  list(query: AssetListQuery = {}): Observable<PagedResult<Asset>> {
    return this.http.get<PagedResult<Asset>>(this.url, { params: this.params(query) });
  }

  map(query: AssetMapQuery): Observable<AssetMarker[]> {
    return this.http.get<AssetMarker[]>(`${this.url}/map`, { params: this.params(query) });
  }

  get(id: number): Observable<Asset> {
    return this.http.get<Asset>(`${this.url}/${id}`);
  }

  create(request: AssetRequest): Observable<Asset> {
    return this.http.post<Asset>(this.url, request);
  }

  update(id: number, request: AssetRequest): Observable<Asset> {
    return this.http.put<Asset>(`${this.url}/${id}`, request);
  }

  retire(id: number): Observable<Asset> {
    return this.http.post<Asset>(`${this.url}/${id}/retire`, {});
  }

  scan(code: string): Observable<Asset> {
    return this.http.get<Asset>(`${this.url}/scan/${encodeURIComponent(code)}`);
  }

  /** The QR image needs the token, so it is fetched as a blob and shown through an object URL. */
  qrImage(id: number): Observable<Blob> {
    return this.http.get(`${this.url}/${id}/qr`, { responseType: 'blob' });
  }

  labelsPdf(ids: number[]): Observable<Blob> {
    let params = new HttpParams();
    ids.forEach(id => (params = params.append('ids', id)));
    return this.http.get(`${this.url}/labels`, { params, responseType: 'blob' });
  }

  private params(values: object): HttpParams {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(values)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return params;
  }
}