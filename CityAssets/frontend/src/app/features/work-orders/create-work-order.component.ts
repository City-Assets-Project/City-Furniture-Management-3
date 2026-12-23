import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-create-work-order',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="create-work-order" />',
})
export class CreateWorkOrderComponent {}
