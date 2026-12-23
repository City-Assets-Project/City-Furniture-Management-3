import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-create-user',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="create-user" />',
})
export class CreateUserComponent {}
