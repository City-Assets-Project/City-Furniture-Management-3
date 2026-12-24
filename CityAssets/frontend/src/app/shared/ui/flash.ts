import { Injectable, inject, signal } from '@angular/core';
import { NavigationStart, Router } from '@angular/router';

/** One success message at the top of the page. It disappears when the user moves to another page. */
@Injectable({ providedIn: 'root' })
export class Flash {
  readonly message = signal('');

  constructor() {
    inject(Router).events.subscribe(event => { if (event instanceof NavigationStart) this.message.set(''); });
  }

  show(message: string): void { this.message.set(message); }
}
