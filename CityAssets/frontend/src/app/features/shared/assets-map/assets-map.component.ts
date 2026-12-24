import { AfterViewInit, Component, ElementRef, OnDestroy, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import L from 'leaflet';
import 'leaflet.markercluster';
import { CityApi } from '../../../core/api/city-api';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { createMap, pinIcon, popup } from '../../../shared/ui/leaflet';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

@Component({ selector: 'app-assets-map', standalone: true, imports: [ReactiveFormsModule, LoadStateComponent], templateUrl: './assets-map.component.html' })
export class AssetsMapComponent implements AfterViewInit, OnDestroy {
  private readonly api = inject(CityApi);
  private readonly router = inject(Router);
  private readonly element = viewChild.required<ElementRef<HTMLDivElement>>('map');
  private readonly label = new LabelPipe();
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

  ngAfterViewInit(): void {
    this.map = createMap(this.element().nativeElement);
    this.map.addLayer(this.pins);
    this.map.on('moveend', () => void this.refresh());
    void this.options.load();
    void this.refresh();
  }

  ngOnDestroy(): void { this.map?.remove(); this.map = undefined; }

  async refresh(): Promise<void> {
    await this.markers.load();
    if (!this.map || this.markers.loading()) return;
    const items = this.markers.data() ?? [];
    this.pins.clearLayers();
    this.pins.addLayers(items.map(item => L.marker([item.latitude, item.longitude], {
      icon: pinIcon('condition', item.condition, item.conditionRating ?? '?'), title: item.code, alt: `${item.assetTypeName} ${item.code}`,
    }).bindPopup(() => popup(`${item.code}, ${item.assetTypeName}`, `${item.street}. ${this.label.transform(item.status)}.`, 'Open asset',
      () => void this.router.navigate(['/asset-details'], { queryParams: { id: item.id } })))));
    this.shown.set(items.length);
  }
}
