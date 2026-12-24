import { Injectable, inject, signal } from '@angular/core';
import { CityApi } from './api/city-api';

/** The unread counter in the menu. */
@Injectable({ providedIn: 'root' })
export class UnreadService {
  private readonly api = inject(CityApi);
  readonly count = signal(0);

  async refresh(): Promise<void> {
    // A missing counter must not disturb the page the user is working on.
    try { this.count.set((await this.api.unreadCount()).count); } catch { /* keep the last number */ }
  }
}
