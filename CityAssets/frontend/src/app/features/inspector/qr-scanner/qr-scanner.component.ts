import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-qr-scanner',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './qr-scanner.component.html',
})
export class QrScannerComponent extends WorkspacePage {
  readonly pageKey = 'qr-scanner';
}
