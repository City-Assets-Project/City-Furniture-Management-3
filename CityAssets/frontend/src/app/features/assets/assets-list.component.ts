import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-assets-list',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="assets-list" />',
})
export class AssetsListComponent {}
