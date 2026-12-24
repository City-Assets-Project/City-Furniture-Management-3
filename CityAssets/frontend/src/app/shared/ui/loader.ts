import { signal } from '@angular/core';
import { describeError } from '../../core/api/api-error';

/** Loads one thing and tracks its state. When calls overlap, only the newest one is shown. */
export class Loader<T> {
  readonly data = signal<T | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  private run = 0;

  constructor(private readonly fetch: () => Promise<T>) {}

  async load(): Promise<void> {
    const run = ++this.run;
    this.loading.set(true);
    this.error.set('');
    try {
      const value = await this.fetch();
      if (run === this.run) this.data.set(value);
    } catch (error) {
      if (run === this.run) { this.data.set(null); this.error.set(describeError(error)); }
    } finally {
      if (run === this.run) this.loading.set(false);
    }
  }
}
