import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { adminSectionFor, navigationFor } from './core/navigation';
import { UnreadService } from './core/unread.service';
import { ConfirmDialogComponent } from './shared/ui/confirm';
import { Flash } from './shared/ui/flash';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ConfirmDialogComponent],
  templateUrl: './app.component.html',
})
export class AppComponent {
  private readonly router = inject(Router);
  readonly auth = inject(AuthService);
  readonly unread = inject(UnreadService);
  readonly flash = inject(Flash);
  readonly menuOpen = signal(false);
  private readonly url = signal('');
  readonly signIn = computed(() => /^\/login(?:[?#]|$)/.test(this.url()));
  /** The menu is only for signed-in staff, never on the public pages. */
  readonly user = computed(() => (this.signIn() || /^\/(public-damage-report|assets\/scan\/)/.test(this.url()) ? null : this.auth.user()));
  readonly navigation = computed(() => { const user = this.user(); return user ? navigationFor(user.role) : []; });
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');
  readonly adminSection = computed(() => this.isAdmin() ? adminSectionFor(this.url()) : undefined);

  constructor() {
    this.router.events.pipe(takeUntilDestroyed()).subscribe(event => {
      if (!(event instanceof NavigationEnd)) return;
      this.url.set(event.urlAfterRedirects);
      this.menuOpen.set(false);
      if (this.user()) void this.unread.refresh();
    });
  }

  signOut(): void {
    this.auth.logout();
    this.unread.count.set(0);
    void this.router.navigate(['/login']);
  }
}
