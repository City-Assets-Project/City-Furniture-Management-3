import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-create-work-order',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './create-work-order.component.html',
})
export class CreateWorkOrderComponent extends WorkspacePage {
  readonly pageKey = 'create-work-order';
}
