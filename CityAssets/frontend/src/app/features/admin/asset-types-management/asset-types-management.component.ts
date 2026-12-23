import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-asset-types-management',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './asset-types-management.component.html',
})
export class AssetTypesManagementComponent extends WorkspacePage {
  readonly pageKey = 'asset-types-management';
}
