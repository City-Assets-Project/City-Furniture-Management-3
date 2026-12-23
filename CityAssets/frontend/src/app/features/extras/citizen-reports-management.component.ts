import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-citizen-reports-management',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="citizen-reports-management" />',
})
export class CitizenReportsManagementComponent {}
