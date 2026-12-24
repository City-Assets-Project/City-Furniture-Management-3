import { AfterViewInit, Component, ElementRef, OnDestroy, effect, input, output, viewChild } from '@angular/core';
import L from 'leaflet';
import { createMap, pinIcon } from './leaflet';

/** One place on the map. With `editable`, a click or a drag of the pin picks a new place. */
@Component({ standalone: true, selector: 'app-location-map', template: `<div #map class="map" role="application" [attr.aria-label]="editable() ? 'Map. Click to set the location.' : 'Location map'"></div>` })
export class LocationMapComponent implements AfterViewInit, OnDestroy {
  readonly latitude = input<number | null>(null);
  readonly longitude = input<number | null>(null);
  readonly editable = input(false);
  readonly picked = output<{ latitude: number; longitude: number }>();
  private readonly element = viewChild.required<ElementRef<HTMLDivElement>>('map');
  private map?: L.Map;
  private marker?: L.Marker;

  constructor() { effect(() => this.place(this.latitude(), this.longitude())); }

  ngAfterViewInit(): void {
    this.map = createMap(this.element().nativeElement);
    if (this.editable()) this.map.on('click', event => this.emit(event.latlng));
    this.place(this.latitude(), this.longitude());
    if (this.marker) this.map.setView(this.marker.getLatLng(), 16);
  }

  ngOnDestroy(): void { this.map?.remove(); }

  private place(latitude: number | null, longitude: number | null): void {
    if (!this.map) return;
    if (latitude === null || longitude === null || Math.abs(latitude) > 90 || Math.abs(longitude) > 180) {
      this.marker?.remove();
      this.marker = undefined;
      return;
    }
    const point: L.LatLngTuple = [latitude, longitude];
    if (this.marker) this.marker.setLatLng(point);
    else {
      this.marker = L.marker(point, { icon: pinIcon('condition', 'good', ''), draggable: this.editable(), keyboard: false, alt: 'Location' }).addTo(this.map);
      this.marker.on('dragend', () => this.emit(this.marker!.getLatLng()));
    }
    if (!this.map.getBounds().contains(point)) this.map.panTo(point);
  }

  private emit(point: L.LatLng): void {
    const { lat, lng } = point.wrap();
    this.picked.emit({ latitude: Number(lat.toFixed(6)), longitude: Number(lng.toFixed(6)) });
  }
}
