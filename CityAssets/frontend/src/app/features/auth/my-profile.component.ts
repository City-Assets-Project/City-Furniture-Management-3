import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="my-profile" />',
})
export class MyProfileComponent {}
