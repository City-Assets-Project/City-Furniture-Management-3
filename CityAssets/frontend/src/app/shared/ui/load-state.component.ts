import { Component, input } from '@angular/core';
import { Loader } from './loader';

/** The loading and error states of a Loader. The page shows its own content when data() is set. */
@Component({
  standalone: true,
  selector: 'app-load-state',
  template: `
    @if (loader().error(); as error) {
      <div class="notice error" role="alert"><strong>{{ error }}</strong> <button type="button" class="small" (click)="loader().load()">Try again</button></div>
    } @else if (loader().loading() && !loader().data()) {
      <p class="panel muted" role="status">Loading…</p>
    }`,
})
export class LoadStateComponent { readonly loader = input.required<Loader<unknown>>(); }
