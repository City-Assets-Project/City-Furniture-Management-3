import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-scan-result',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="scan-result" />',
})
export class ScanResultComponent {}
