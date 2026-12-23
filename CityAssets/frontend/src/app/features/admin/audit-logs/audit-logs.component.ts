import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './audit-logs.component.html',
})
export class AuditLogsComponent extends WorkspacePage {
  readonly pageKey = 'audit-logs';
}
