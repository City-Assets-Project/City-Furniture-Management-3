import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export interface CurrentUser {
  id: number;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: string;
  districtId: number | null;
  districtName: string | null;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: CurrentUser;
}

const TOKEN_KEY = 'cityassets-api-token';
const EXPIRES_KEY = 'cityassets-api-token-expires';
const USER_KEY = 'cityassets-api-user';

/** FR-02 and FR-03: logs in against the API, keeps the token and the user, and says when the token has expired. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  readonly user = signal<CurrentUser | null>(this.readUser());

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      tap(response => {
        localStorage.setItem(TOKEN_KEY, response.token);
        localStorage.setItem(EXPIRES_KEY, response.expiresAt);
        localStorage.setItem(USER_KEY, JSON.stringify(response.user));
        this.user.set(response.user);
      }),
    );
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(EXPIRES_KEY);
    localStorage.removeItem(USER_KEY);
    this.user.set(null);
  }

  /** The token, or null when there is none or it has expired. */
  token(): string | null {
    const token = localStorage.getItem(TOKEN_KEY);
    const expires = localStorage.getItem(EXPIRES_KEY);
    if (!token || !expires || new Date(expires).getTime() <= Date.now()) {
      return null;
    }
    return token;
  }

  isLoggedIn(): boolean {
    return this.token() !== null;
  }

  private readUser(): CurrentUser | null {
    try {
      return JSON.parse(localStorage.getItem(USER_KEY) ?? 'null');
    } catch {
      return null;
    }
  }
}