import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { CurrentUser, LoginResponse } from '../../shared/maintenance/maintenance-models';
import { clearToken, readToken, writeToken } from './token';

/** Who is signed in. The API checks every request again: hiding a link here is not a permission. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  readonly user = signal<CurrentUser | null>(null);

  /** The signed-in user, restored from the saved token after a page reload. */
  async current(): Promise<CurrentUser | null> {
    if (this.user()) return this.user();
    if (!readToken()) return null;
    try {
      this.user.set(await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me')));
    } catch (error) {
      if (error instanceof HttpErrorResponse && [401, 403].includes(error.status)) this.logout();
    }
    return this.user();
  }

  async login(email: string, password: string): Promise<CurrentUser> {
    const response = await firstValueFrom(this.http.post<LoginResponse>('/api/auth/login', { email: email.trim(), password }));
    writeToken(response.token);
    this.user.set(response.user);
    return response.user;
  }

  logout(): void {
    clearToken();
    this.user.set(null);
  }
}
