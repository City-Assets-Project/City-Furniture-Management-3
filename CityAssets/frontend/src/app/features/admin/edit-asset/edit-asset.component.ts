import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-edit-asset',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './edit-asset.component.html',
})
export class EditAssetComponent extends WorkspacePage {
  readonly pageKey = 'edit-asset';
}
