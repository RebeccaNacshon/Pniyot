import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { LoginResponse } from '../../api/models';
import { API_BASE_URL } from '../api-config';

const STORAGE_KEY = 'pniyot.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly loginUrl = `${inject(API_BASE_URL)}/auth/login`;

  private readonly session = signal<LoginResponse | null>(readSavedSession());

  readonly user = computed(() => this.session()?.displayName ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);

  isLoggedIn(): boolean {
    const session = this.session();
    return !!session && new Date(session.expiresAt).getTime() > Date.now();
  }

  login(userName: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(this.loginUrl, { userName, password }).pipe(
      tap((session) => {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
        this.session.set(session);
      }),
    );
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
  }
}

function readSavedSession(): LoginResponse | null {
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    return saved ? (JSON.parse(saved) as LoginResponse) : null;
  } catch {
    return null;
  }
}
