import { Component, inject, AfterViewInit, OnDestroy, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import * as L from 'leaflet';
import 'leaflet.markercluster';
import { MaintenanceApi, describeError } from '../../../shared/maintenance/maintenance-api';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { Priority } from '../../../shared/maintenance/maintenance-models';
import { WorkOrderListPanelComponent } from '../../../shared/maintenance/work-order-list-panel.component';

const COLORS: Record<Priority,string> = {Low:'#2980b9',Medium:'#d9a514',High:'#e57524',Urgent:'#b42318'};
@Component({ standalone:true, selector:'app-my-work-orders', imports:[CommonModule,RouterLink,WorkOrderListPanelComponent],
  styleUrls:['../../../shared/maintenance/maintenance.css'],templateUrl: './my-work-orders.component.html'})
export class MyWorkOrdersComponent implements AfterViewInit, OnDestroy {
  @ViewChild('map',{static:true}) private readonly mapElement!: ElementRef<HTMLDivElement>;
  private readonly api = inject(MaintenanceApi); private readonly router = inject(Router); readonly auth = inject(MaintenanceAuth);
  private map?: L.Map; private markers?: L.MarkerClusterGroup; private destroyed = false; count=0; loading=false; error='';
  ngAfterViewInit(): void {
    this.map=L.map(this.mapElement.nativeElement).setView([31.95,35.92],12);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:19,attribution:'&copy; OpenStreetMap contributors'}).addTo(this.map);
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
        const color=COLORS[point.priority] || '#64748b';
        const icon=L.divIcon({className:'',html:`<span style="display:block;width:19px;height:19px;background:${color};border:2px solid white;border-radius:50%;box-shadow:0 1px 5px #0005"></span>`,iconSize:[19,19],iconAnchor:[9,9]});
        const marker=L.marker([point.latitude,point.longitude],{icon,title:point.assetCode});
        const popup=document.createElement('div'); const title=document.createElement('strong'); title.textContent=`#${point.id} · ${point.assetCode}`; popup.append(title);
        const description=document.createElement('p'); description.textContent=`${point.title} · ${point.priority} · ${point.status}${point.isOverdue?' · Overdue':''}`; popup.append(description);
        const link=document.createElement('button');link.type='button';link.textContent='Open order';link.addEventListener('click',()=>void this.router.navigate(['/work-orders',point.id]));popup.append(link);
        marker.bindPopup(popup);this.markers.addLayer(marker);
      }
      if(points.length)this.map.fitBounds(this.markers.getBounds(),{padding:[25,25],maxZoom:15});
    }catch(error){if(!this.destroyed)this.error=describeError(error);}finally{this.loading=false;}
  }
  ngOnDestroy():void {this.destroyed=true;this.map?.remove();this.map=undefined;this.markers=undefined;}
}
