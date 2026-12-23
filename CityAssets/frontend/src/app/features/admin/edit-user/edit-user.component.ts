import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-edit-user',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './edit-user.component.html',
})
export class EditUserComponent extends WorkspacePage {
  readonly pageKey = 'edit-user';
}
