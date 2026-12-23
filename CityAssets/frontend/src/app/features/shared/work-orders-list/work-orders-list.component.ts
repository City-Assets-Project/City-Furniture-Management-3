import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { WorkOrderListPanelComponent } from '../../../shared/maintenance/work-order-list-panel.component';

@Component({ standalone: true, selector: 'app-work-orders-list', imports:[CommonModule, RouterLink, WorkOrderListPanelComponent],
  styleUrls:['../../../shared/maintenance/maintenance.css'], templateUrl: './work-orders-list.component.html'})
export class WorkOrdersListComponent { readonly auth = inject(MaintenanceAuth); }
