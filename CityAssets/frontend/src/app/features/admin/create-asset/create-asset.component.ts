import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-create-asset',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './create-asset.component.html',
})
export class CreateAssetComponent extends WorkspacePage {
  readonly pageKey = 'create-asset';
}
