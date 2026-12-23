import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-qr-scanner',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="qr-scanner" />',
})
export class QrScannerComponent {}
