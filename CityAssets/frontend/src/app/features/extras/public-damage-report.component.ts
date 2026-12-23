import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-public-damage-report',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="public-damage-report" />',
})
export class PublicDamageReportComponent {}
