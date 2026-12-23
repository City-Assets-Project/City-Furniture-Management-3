import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-citizen-reports-management',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './citizen-reports-management.component.html',
})
export class CitizenReportsManagementComponent extends WorkspacePage {
  readonly pageKey = 'citizen-reports-management';
}
