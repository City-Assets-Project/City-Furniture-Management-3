import { AfterViewInit, Component, ElementRef, OnDestroy, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import L from 'leaflet';
import 'leaflet.markercluster';
import { CityApi } from '../../../core/api/city-api';
import { AuthService } from '../../../core/auth/auth.service';
import { CITY_CENTRE, createMap, pinIcon, popup } from '../../../shared/ui/leaflet';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

@Component({ selector: 'app-assets-map', standalone: true, imports: [ReactiveFormsModule, RouterLink, LoadStateComponent], templateUrl: './assets-map.component.html' })
export class AssetsMapComponent implements AfterViewInit, OnDestroy {
  private readonly api = inject(CityApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);
  private readonly element = viewChild.required<ElementRef<HTMLDivElement>>('map');
  private readonly pins = L.markerClusterGroup({ showCoverageOnHover: false, maxClusterRadius: 40 });
  private map?: L.Map;
  readonly shown = signal(0);
  readonly filters = inject(FormBuilder).nonNullable.group({ assetTypeId: '', districtId: '', condition: '' });
  readonly options = new Loader(async () => {
    const [types, districts] = await Promise.all([this.api.assetTypes(), this.api.districts()]);
    return { types, districts };
  });
  /** Only the visible part of the map is loaded. */
  readonly markers = new Loader(() => {
    const box = this.map!.getBounds();
    const clamp = (value: number, limit: number) => Math.max(-limit, Math.min(limit, value));
    return this.api.assetMarkers({
      ...this.filters.getRawValue(), minLat: clamp(box.getSouth(), 90), maxLat: clamp(box.getNorth(), 90),
      minLng: clamp(box.getWest(), 180), maxLng: clamp(box.getEast(), 180),
    });
  });

  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe(query => {
      this.filters.setValue({
        assetTypeId: query.get('assetTypeId') ?? '',
        districtId: query.get('districtId') ?? '',
        condition: query.get('condition') ?? '',
      });
      if (this.map) void this.refresh();
    });
  }

  ngAfterViewInit(): void {
    const query = this.route.snapshot.queryParamMap;
    const lat = Number(query.get('lat') ?? NaN);
    const lng = Number(query.get('lng') ?? NaN);
    const hasPoint = Math.abs(lat) <= 90 && Math.abs(lng) <= 180;
    this.map = createMap(this.element().nativeElement, hasPoint ? [lat, lng] : CITY_CENTRE, hasPoint ? 17 : 13);
    this.map.addLayer(this.pins);
    this.map.on('moveend', () => void this.refresh());
    void this.options.load();
    void this.refresh();
  }

  ngOnDestroy(): void { this.map?.remove(); this.map = undefined; }

  applyFilters(): void {
    const { assetTypeId, districtId, condition } = this.filters.getRawValue();
    void this.router.navigate([], {
      relativeTo: this.route, queryParamsHandling: 'merge',
      queryParams: { assetTypeId: assetTypeId || null, districtId: districtId || null, condition: condition || null },
    });
  }

  async refresh(): Promise<void> {
    await this.markers.load();
    if (!this.map || this.markers.loading()) return;
    const items = this.markers.data() ?? [];
    this.pins.clearLayers();
    this.pins.addLayers(items.map(item => L.marker([item.latitude, item.longitude], {
      icon: pinIcon('condition', item.condition, item.conditionRating ?? '?'), title: item.code, alt: `${item.assetTypeName} ${item.code}`,
    }).bindPopup(() => {
      const condition = item.conditionRating === null ? 'Not inspected' : `Condition: ${item.conditionRating}/5`;
      const role = this.auth.user()?.role;
      const inspection = role === 'Admin' || role === 'Inspector'
        ? { label: 'New inspection', run: () => void this.router.navigate(['/new-inspection'], { queryParams: { assetId: item.id } }) }
        : undefined;
      return popup(`${item.code}, ${item.assetTypeName}`, `${item.street}. ${condition}.`, 'Open asset',
        () => void this.router.navigate(['/asset-details'], { queryParams: { id: item.id } }), inspection);
    })));
    this.shown.set(items.length);
  }
}
