import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-maintenance-reports',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './maintenance-reports.component.html',
})
export class MaintenanceReportsComponent extends WorkspacePage {
  readonly pageKey = 'maintenance-reports';
}
