import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-districts-management',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="districts-management" />',
})
export class DistrictsManagementComponent {}
