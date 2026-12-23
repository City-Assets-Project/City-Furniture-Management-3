import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-assets-map',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './assets-map.component.html',
})
export class AssetsMapComponent extends WorkspacePage {
  readonly pageKey = 'assets-map';
}
