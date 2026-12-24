import { Component, input, output } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { Page } from '../maintenance/maintenance-models';

@Component({
  standalone: true,
  selector: 'app-pager',
  imports: [DecimalPipe],
  template: `
    @let p = page();
    <div class="pager">
      <span>{{ first() | number }} to {{ first() + p.items.length - 1 | number }} of {{ p.totalCount | number }}</span>
      @if (p.totalPages > 1) {
        <span class="actions">
          <button type="button" class="small" [disabled]="p.page <= 1" (click)="go.emit(p.page - 1)">Previous</button>
          <button type="button" class="small" [disabled]="p.page >= p.totalPages" (click)="go.emit(p.page + 1)">Next</button>
        </span>
      }
    </div>`,
})
export class PagerComponent {
  readonly page = input.required<Page<unknown>>();
  readonly go = output<number>();
  first(): number { return (this.page().page - 1) * this.page().pageSize + 1; }
}
