import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-scan-result',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './scan-result.component.html',
})
export class ScanResultComponent extends WorkspacePage {
  readonly pageKey = 'scan-result';
}
