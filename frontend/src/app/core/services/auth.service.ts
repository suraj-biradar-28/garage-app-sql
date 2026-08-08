import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, BehaviorSubject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse } from '../models/models';

const TOKEN_KEY = 'garageapp_token';
const ROLE_KEY = 'garageapp_role';
const USERID_KEY = 'garageapp_userid';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private currentRole$ = new BehaviorSubject<string | null>(localStorage.getItem(ROLE_KEY));

  constructor(private http: HttpClient) {}

  register(payload: { name: string; phone: string; email: string; password: string; role: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/register`, payload).pipe(tap(r => this.store(r)));
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/login`, { email, password }).pipe(tap(r => this.store(r)));
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(ROLE_KEY);
    localStorage.removeItem(USERID_KEY);
    this.currentRole$.next(null);
  }

  private store(r: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, r.token);
    localStorage.setItem(ROLE_KEY, r.role);
    localStorage.setItem(USERID_KEY, String(r.userId));
    this.currentRole$.next(r.role);
  }

  get token(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  get role(): string | null {
    return localStorage.getItem(ROLE_KEY);
  }

  get userId(): number | null {
    const v = localStorage.getItem(USERID_KEY);
    return v ? Number(v) : null;
  }

  get isLoggedIn(): boolean {
    return !!this.token;
  }

  roleChanges(): Observable<string | null> {
    return this.currentRole$.asObservable();
  }
}
