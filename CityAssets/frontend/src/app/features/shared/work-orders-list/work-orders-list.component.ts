import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { WorkOrderListPanelComponent } from '../../../shared/maintenance/work-order-list-panel.component';

@Component({ standalone: true, selector: 'app-work-orders-list', imports:[CommonModule, RouterLink, WorkOrderListPanelComponent], templateUrl: './work-orders-list.component.html'})
export class WorkOrdersListComponent { readonly auth = inject(AuthService); }
