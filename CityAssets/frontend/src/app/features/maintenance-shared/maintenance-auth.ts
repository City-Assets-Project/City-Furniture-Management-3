import { Injectable, inject, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MaintenanceApi } from './maintenance-api';
import { CurrentUser, Role } from './maintenance-models';

@Injectable({ providedIn: 'root' })
export class MaintenanceAuth {
  private readonly api = inject(MaintenanceApi);
  readonly user = signal<CurrentUser | null>(null);
  async refresh(): Promise<CurrentUser | null> {
    if (!this.api.token()) { this.user.set(null); return null; }
    try { const current = await this.api.me(); this.user.set(current); return current; }
    catch (error) {
      this.user.set(null);
      if (error instanceof HttpErrorResponse && [401, 403].includes(error.status)) this.api.clearToken();
      return null;
    }
  }
  async login(email: string, password: string): Promise<CurrentUser> {
    const response = await this.api.login(email.trim(), password);
    this.api.setToken(response.token); this.user.set(response.user);
    return response.user;
  }
  logout(): void { this.api.clearToken(); this.user.set(null); }
}
export function maintenanceGuard(roles: Role[]): CanActivateFn {
  return async (_route, state) => {
    const auth = inject(MaintenanceAuth), router = inject(Router);
    const user = await auth.refresh();
    if (user && roles.includes(user.role)) return true;
    return router.createUrlTree(['/maintenance-access'], { queryParams: { returnUrl: state.url, denied: user ? 1 : null } });
  };
}
