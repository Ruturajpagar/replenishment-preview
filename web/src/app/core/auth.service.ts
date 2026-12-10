import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface CurrentUser {
  email: string;
  roles: string[];
}

/**
 * Who is signed in. The session itself is the HttpOnly cookie set by the API, which JavaScript cannot read;
 * this service only keeps the user's email and roles so the screens can show the right pages.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http: HttpClient;
  private readonly user = signal<CurrentUser | null>(null);

  readonly currentUser = this.user.asReadonly();
  readonly isSignedIn = computed(() => this.user() !== null);
  readonly isAdmin = computed(() => this.user()?.roles.includes('Admin') ?? false);

  constructor(http: HttpClient) {
    this.http = http;
  }

  async login(email: string, password: string): Promise<void> {
    const user = await firstValueFrom(this.http.post<CurrentUser>('/api/auth/login', { email, password }));
    this.user.set(user);
  }

  async logout(): Promise<void> {
    try {
      await firstValueFrom(this.http.post('/api/auth/logout', null));
    } finally {
      this.user.set(null);
    }
  }

  /** Asks the API who owns the cookie (after a page reload). Returns false when there is no valid session. */
  async restoreSession(): Promise<boolean> {
    if (this.user()) {
      return true;
    }

    try {
      this.user.set(await firstValueFrom(this.http.get<CurrentUser>('/api/auth/me')));
      return true;
    } catch {
      return false;
    }
  }

  /** Forgets the user without calling the API, e.g. when the API reports the session has expired. */
  clear(): void {
    this.user.set(null);
  }
}
