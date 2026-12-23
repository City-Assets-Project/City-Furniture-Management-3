import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-users-list',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="users-list" />',
})
export class UsersListComponent {}
