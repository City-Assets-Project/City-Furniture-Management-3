import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-public-damage-report',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './public-damage-report.component.html',
})
export class PublicDamageReportComponent extends WorkspacePage {
  readonly pageKey = 'public-damage-report';
}
