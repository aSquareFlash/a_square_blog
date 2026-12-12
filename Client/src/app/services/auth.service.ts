import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { AuthRole, AuthSession, AuthUser, LoginRequest, RegisterUserRequest } from '../models';

const STORAGE_KEY = 'squareblog-auth-session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly storedUser = this.readStoredUser();
  private readonly storedToken = this.readStoredToken();

  readonly currentUser = signal<AuthUser | null>(this.storedUser);
  readonly username = signal(this.storedUser?.username ?? '');
  readonly role = signal<AuthRole>(this.storedUser?.role ?? 'Viewer');
  readonly token = signal(this.storedToken);
  readonly isLoggedIn = signal(!!this.storedUser && !!this.storedToken);

  login(payload: LoginRequest): Observable<AuthSession> {
    return this.http.post<AuthSession>('/api/auth/login', payload).pipe(
      tap((session) => this.storeSession(session))
    );
  }

  register(payload: RegisterUserRequest): Observable<AuthSession> {
    return this.http.post<AuthSession>('/api/auth/register', payload).pipe(
      tap((session) => this.storeSession(session))
    );
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.currentUser.set(null);
    this.username.set('');
    this.role.set('Viewer');
    this.token.set('');
    this.isLoggedIn.set(false);
  }

  canWritePosts(): boolean {
    return this.role() === 'Admin' || this.role() === 'Editor';
  }

  canModeratePosts(): boolean {
    return this.role() === 'Admin';
  }

  private readStoredUser(): AuthUser | null {
    const session = this.readStoredSession();
    return session?.user ?? null;
  }

  private readStoredToken(): string {
    const session = this.readStoredSession();
    return session?.token ?? '';
  }

  private readStoredSession(): AuthSession | null {
    if (typeof localStorage === 'undefined') {
      return null;
    }

    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as AuthSession;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }

  private storeSession(session: AuthSession): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    this.currentUser.set(session.user);
    this.username.set(session.user.username);
    this.role.set(session.user.role);
    this.token.set(session.token);
    this.isLoggedIn.set(true);
  }
}
