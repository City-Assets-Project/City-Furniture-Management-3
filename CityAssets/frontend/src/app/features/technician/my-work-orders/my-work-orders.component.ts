import { Component, inject, AfterViewInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import L from 'leaflet';
import 'leaflet.markercluster';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { AuthService } from '../../../core/auth/auth.service';
import { Priority } from '../../../shared/maintenance/maintenance-models';
import { WorkOrderListPanelComponent } from '../../../shared/maintenance/work-order-list-panel.component';
import { createMap, pinIcon, popup as buildPopup } from '../../../shared/ui/leaflet';

/** The number shown on each pin, so priority never depends on colour alone. */
const LEVEL: Record<Priority, number> = { Low: 1, Medium: 2, High: 3, Urgent: 4 };
@Component({ standalone:true, selector:'app-my-work-orders', imports:[CommonModule,RouterLink,WorkOrderListPanelComponent], templateUrl: './my-work-orders.component.html'})
export class MyWorkOrdersComponent implements AfterViewInit, OnDestroy {
  @ViewChild('map',{static:true}) private readonly mapElement!: ElementRef<HTMLDivElement>;
  private readonly api = inject(MaintenanceApi); private readonly router = inject(Router); readonly auth = inject(AuthService);
  private map?: L.Map; private markers?: L.MarkerClusterGroup; private destroyed = false; count=0; loading=false; error='';
  ngAfterViewInit(): void {
    this.map = createMap(this.mapElement.nativeElement);
    this.markers=L.markerClusterGroup({showCoverageOnHover:false,maxClusterRadius:40}); this.map.addLayer(this.markers);
    void this.refreshMap();
  }
  async refreshMap(): Promise<void> {
    if (this.loading || !this.map || !this.markers) return;
    this.loading=true;this.error='';
    try {
      const points=await this.api.myMap(); if(this.destroyed || !this.markers || !this.map)return;
      this.markers.clearLayers(); this.count=points.length;
      for(const point of points){
        const marker = L.marker([point.latitude, point.longitude], { icon: pinIcon('priority', point.priority, LEVEL[point.priority]), title: point.assetCode, alt: point.title });
        const popup = buildPopup(point.title, `${point.assetCode}, ${point.priority.toLowerCase()} priority${point.isOverdue ? ', overdue' : ''}.`, 'Open order', () => void this.router.navigate(['/work-orders', point.id]));
        marker.bindPopup(popup);this.markers.addLayer(marker);
      }
      if(points.length)this.map.fitBounds(this.markers.getBounds(),{padding:[25,25],maxZoom:15});
    }catch(error){if(!this.destroyed)this.error=describeError(error);}finally{this.loading=false;}
  }
  ngOnDestroy():void {this.destroyed=true;this.map?.remove();this.map=undefined;this.markers=undefined;}
}
