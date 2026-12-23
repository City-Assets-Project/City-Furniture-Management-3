import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-asset-types-management',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="asset-types-management" />',
})
export class AssetTypesManagementComponent {}
