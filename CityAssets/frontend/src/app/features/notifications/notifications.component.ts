import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="notifications" />',
})
export class NotificationsComponent {}
