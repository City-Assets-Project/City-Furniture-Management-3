import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-create-asset',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="create-asset" />',
})
export class CreateAssetComponent {}
