import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './my-profile.component.html',
})
export class MyProfileComponent extends WorkspacePage {
  readonly pageKey = 'my-profile';
}
