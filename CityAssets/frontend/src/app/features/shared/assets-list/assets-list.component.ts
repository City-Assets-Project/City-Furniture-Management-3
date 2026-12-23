import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-assets-list',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './assets-list.component.html',
})
export class AssetsListComponent extends WorkspacePage {
  readonly pageKey = 'assets-list';
}
