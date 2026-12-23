import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="login" />',
})
export class LoginComponent {}
