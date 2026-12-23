import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-work-orders-list',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './work-orders-list.component.html',
})
export class WorkOrdersListComponent extends WorkspacePage {
  readonly pageKey = 'work-orders-list';
}
