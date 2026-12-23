import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-qr-labels',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="qr-labels" />',
})
export class QrLabelsComponent {}
