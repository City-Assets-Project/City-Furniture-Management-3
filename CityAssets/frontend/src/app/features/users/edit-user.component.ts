import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-edit-user',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="edit-user" />',
})
export class EditUserComponent {}
