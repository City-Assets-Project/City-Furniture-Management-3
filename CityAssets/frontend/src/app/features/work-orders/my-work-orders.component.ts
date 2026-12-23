import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-my-work-orders',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="my-work-orders" />',
})
export class MyWorkOrdersComponent {}
