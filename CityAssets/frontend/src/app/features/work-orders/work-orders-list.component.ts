import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MaintenanceAuth } from '../maintenance-shared/maintenance-auth';
import { WorkOrderListPanelComponent } from '../maintenance-shared/work-order-list-panel.component';

@Component({ standalone: true, selector: 'app-work-orders-list', imports:[CommonModule, RouterLink, WorkOrderListPanelComponent],
  styleUrls:['../maintenance-shared/maintenance.css'], template:`<section class="card maintenance"><p class="tag">MAINTENANCE · FR-17–21</p><h1>Work orders</h1>
  <p class="subtle">{{auth.user()?.fullName}} · {{auth.user()?.role}} · <a routerLink="/maintenance-access">Switch account</a></p>
  <p>Search, filter and open maintenance orders. Technicians see only their assigned orders.</p>
  <div class="actions"><a class="button primary" *ngIf="auth.user()?.role !== 'Technician'" routerLink="/create-work-order">Create work order</a><a class="button" *ngIf="auth.user()?.role === 'Technician'" routerLink="/my-work-orders">My work orders &amp; map</a></div>
  <app-work-order-list-panel /></section>`})
export class WorkOrdersListComponent { readonly auth = inject(MaintenanceAuth); }
