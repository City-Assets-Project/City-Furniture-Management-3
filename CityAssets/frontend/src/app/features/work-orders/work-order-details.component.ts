import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-work-order-details',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="work-order-details" />',
})
export class WorkOrderDetailsComponent {}
