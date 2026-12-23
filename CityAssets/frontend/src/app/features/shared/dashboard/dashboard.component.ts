import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent extends WorkspacePage {
  readonly pageKey = 'dashboard';
}
