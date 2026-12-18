import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';

export interface Session {
  accessToken: string;
  expiresAtUtc: string;
  email: string;
  fullName: string;
  roles: string[];
}

const STORAGE_KEY = 'sivepp.session';

/**
 * Maneja la sesión del usuario (token JWT).
 * Se guarda en sessionStorage: sobrevive a un refresh pero se elimina al cerrar la pestaña.
 * La autorización real siempre la decide el backend; aquí solo se adapta la interfaz.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(this.restore());

  readonly user = this.session.asReadonly();
  readonly isAdmin = computed(() => this.session()?.roles.includes('Admin') ?? false);
  readonly roleLabel = computed(() => (this.isAdmin() ? 'Administrador' : 'Operador'));

  get token(): string | null {
    return this.hasValidSession() ? this.session()!.accessToken : null;
  }

  hasValidSession(): boolean {
    const session = this.session();
    return !!session && new Date(session.expiresAtUtc).getTime() > Date.now();
  }

  login(email: string, password: string): Observable<void> {
    return this.http.post<Session>('/api/auth/login', { email, password }).pipe(
      tap((session) => {
        sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
        this.session.set(session);
      }),
      map(() => undefined),
    );
  }

  logout(): void {
    sessionStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    void this.router.navigate(['/login']);
  }

  private restore(): Session | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as Session) : null;
  }
}
