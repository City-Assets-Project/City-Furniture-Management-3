import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-work-orders-list',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="work-orders-list" />',
})
export class WorkOrdersListComponent {}
