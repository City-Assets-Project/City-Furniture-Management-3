import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-asset-details',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="asset-details" />',
})
export class AssetDetailsComponent {}
