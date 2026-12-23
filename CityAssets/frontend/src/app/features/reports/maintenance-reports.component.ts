import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-maintenance-reports',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="maintenance-reports" />',
})
export class MaintenanceReportsComponent {}
