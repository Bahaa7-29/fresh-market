import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap, finalize } from 'rxjs';

export interface AuthUser {
  userId: number;
  fullName: string;
  username: string;
  email: string;
  role: 'Admin' | 'Customer';
}

export interface AuthResponse extends AuthUser {
  token: string;
}

export interface RegisterPayload {
  fullName: string;
  username: string;
  email: string;
  password: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);

  private readonly apiUrl = 'https://localhost:7297/api/auth';
  private readonly tokenKey = 'fresh-market-token';
  private readonly userKey = 'fresh-market-user';

  login(username: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/login`, { username, password }).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  register(payload: RegisterPayload): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.apiUrl}/register`, payload).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  logout(): void {
    const token = this.getToken();

    if (token) {
      const headers = new HttpHeaders({ Authorization: `Bearer ${token}` });
      this.http.post(`${this.apiUrl}/logout`, {}, { headers }).pipe(
        finalize(() => this.clearSessionAndRedirect())
      ).subscribe({
        error: () => {}
      });
    } else {
      this.clearSessionAndRedirect();
    }
  }

  getToken(): string | null {
    const token = localStorage.getItem(this.tokenKey);
    if (!token) return null;

    if (this.isTokenExpired(token)) {
      localStorage.removeItem(this.tokenKey);
      localStorage.removeItem(this.userKey);
      return null;
    }
    return token;
  }

  getUser(): AuthUser | null {
    if (!this.getToken()) return null;
    const raw = localStorage.getItem(this.userKey);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthUser;
    } catch {
      return null;
    }
  }

  isLoggedIn(): boolean {
    return !!this.getToken() && !!this.getUser();
  }

  isAdmin(): boolean {
    return this.isLoggedIn() && this.getUser()?.role === 'Admin';
  }

  isCustomer(): boolean {
    return this.isLoggedIn() && this.getUser()?.role === 'Customer';
  }

  clearSessionAndRedirect(): void {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.userKey);
    sessionStorage.clear();
    this.router.navigate(['/login'], { replaceUrl: true });
  }

  private saveSession(res: AuthResponse): void {
    localStorage.setItem(this.tokenKey, res.token);
    const user: AuthUser = {
      userId: res.userId,
      fullName: res.fullName,
      username: res.username,
      email: res.email,
      role: res.role
    };
    localStorage.setItem(this.userKey, JSON.stringify(user));
  }

  private isTokenExpired(token: string): boolean {
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      if (!payload.exp) return false;
      return Date.now() >= payload.exp * 1000;
    } catch {
      return true;
    }
  }
}