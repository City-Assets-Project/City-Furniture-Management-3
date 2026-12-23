import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-create-user',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './create-user.component.html',
})
export class CreateUserComponent extends WorkspacePage {
  readonly pageKey = 'create-user';
}
