import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './notifications.component.html',
})
export class NotificationsComponent extends WorkspacePage {
  readonly pageKey = 'notifications';
}
