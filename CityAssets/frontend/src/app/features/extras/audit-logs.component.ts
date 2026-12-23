import { Component } from '@angular/core';
import { WorkspacePageComponent } from '../../shared/workspace-page.component';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [WorkspacePageComponent],
  template: '<app-workspace-page pageKey="audit-logs" />',
})
export class AuditLogsComponent {}
