import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-districts-management',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './districts-management.component.html',
})
export class DistrictsManagementComponent extends WorkspacePage {
  readonly pageKey = 'districts-management';
}
