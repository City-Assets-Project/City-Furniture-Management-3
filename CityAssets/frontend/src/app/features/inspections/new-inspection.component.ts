import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-new-inspection',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="new-inspection" />',
})
export class NewInspectionComponent {}
