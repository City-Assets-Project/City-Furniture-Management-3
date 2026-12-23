import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-my-work-orders',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './my-work-orders.component.html',
})
export class MyWorkOrdersComponent extends WorkspacePage {
  readonly pageKey = 'my-work-orders';
}
