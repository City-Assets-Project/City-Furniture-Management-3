import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-new-inspection',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './new-inspection.component.html',
})
export class NewInspectionComponent extends WorkspacePage {
  readonly pageKey = 'new-inspection';
}
