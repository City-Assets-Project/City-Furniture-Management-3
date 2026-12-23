import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-qr-labels',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './qr-labels.component.html',
})
export class QrLabelsComponent extends WorkspacePage {
  readonly pageKey = 'qr-labels';
}
