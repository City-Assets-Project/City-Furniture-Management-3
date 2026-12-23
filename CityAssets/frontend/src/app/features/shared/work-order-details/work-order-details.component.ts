import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-work-order-details',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './work-order-details.component.html',
})
export class WorkOrderDetailsComponent extends WorkspacePage {
  readonly pageKey = 'work-order-details';
}
