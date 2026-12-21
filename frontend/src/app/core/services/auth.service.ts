import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import {
  AuthResponse,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
  UserProfile
} from '../models/auth.models';

const TOKEN_KEY = 'addis_housing_token';
const USER_KEY = 'addis_housing_user';
const LANG_KEY = 'addis_housing_lang';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly translate = inject(TranslateService);

  private readonly userSignal = signal<UserProfile | null>(this.loadStoredUser());
  private readonly langSignal = signal<'en' | 'am'>(this.loadStoredLanguage());

  readonly currentUser = this.userSignal.asReadonly();
  readonly currentLang = this.langSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.userSignal() !== null && this.getToken() !== null);
  readonly isSeeker = computed(() => this.userSignal()?.isSeeker ?? false);
  readonly isOwner = computed(() => this.userSignal()?.isOwner ?? false);
  readonly isAdmin = computed(() => this.userSignal()?.isAdmin ?? false);
  readonly isChecker = computed(() => {
    const u = this.userSignal();
    if (u?.isChecker) return true;
    const token = this.getToken();
    if (!token) return false;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      return payload?.is_checker === 'true' || payload?.is_checker === true;
    } catch {
      return false;
    }
  });

  constructor() {}

  getStoredLanguage(): 'en' | 'am' {
    return this.loadStoredLanguage();
  }

  applyInitialLanguage(lang: 'en' | 'am'): void {
    this.langSignal.set(lang);
    document.documentElement.lang = lang;
  }

  getToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_CONFIG.baseUrl}/api/auth/register`, request)
      .pipe(tap((res) => {
        if (res.accessToken) {
          this.setSession(res);
        }
      }));
  }

  verifyEmail(email: string, otp: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_CONFIG.baseUrl}/api/auth/verify-email`, { email, otp })
      .pipe(tap((res) => {
        if (res.accessToken) {
          this.setSession(res);
        }
      }));
  }

  resendVerification(email: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${API_CONFIG.baseUrl}/api/auth/resend-verification`, { email });
  }

  verifyPhone(phone: string, otp: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_CONFIG.baseUrl}/api/auth/verify-phone`, { phone, otp })
      .pipe(tap((res) => {
        if (res.accessToken) {
          this.setSession(res);
        }
      }));
  }

  resendPhoneVerification(phone: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${API_CONFIG.baseUrl}/api/auth/resend-phone-verification`, { phone });
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_CONFIG.baseUrl}/api/auth/login`, request)
      .pipe(tap((res) => this.setSession(res)));
  }

  logout(): void {
    const token = this.getToken();
    if (token) {
      this.http.post(`${API_CONFIG.baseUrl}/api/auth/logout`, {}).subscribe({ error: () => {} });
    }
    this.clearSession();
  }

  clearSession(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this.userSignal.set(null);
  }

  getProfile(): Observable<UserProfile> {
    return this.http
      .get<UserProfile>(`${API_CONFIG.baseUrl}/api/users/me`)
      .pipe(tap((user) => this.updateStoredUser(user)));
  }

  updateProfile(request: UpdateProfileRequest): Observable<UserProfile> {
    return this.http
      .put<UserProfile>(`${API_CONFIG.baseUrl}/api/users/me`, request)
      .pipe(tap((user) => this.updateStoredUser(user)));
  }

  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.http.post<void>(`${API_CONFIG.baseUrl}/api/auth/change-password`, request);
  }

  forgotPassword(email: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${API_CONFIG.baseUrl}/api/auth/forgot-password`, { email });
  }

  resetPassword(email: string, otp: string, newPassword: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${API_CONFIG.baseUrl}/api/auth/reset-password`, {
      email,
      otp,
      newPassword
    });
  }

  setLanguage(lang: 'en' | 'am'): void {
    this.langSignal.set(lang);
    localStorage.setItem(LANG_KEY, lang);
    document.documentElement.lang = lang;
    this.translate.use(lang);

    const user = this.userSignal();
    if (user && this.getToken()) {
      this.updateProfile({
        fullName: user.fullName,
        preferredLanguage: lang,
        isSeeker: user.isSeeker,
        isOwner: user.isOwner
      }).subscribe({ error: () => {} });
    }
  }

  private setSession(res: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, res.accessToken);
    this.updateStoredUser(res.user);
    if (res.user.preferredLanguage === 'en' || res.user.preferredLanguage === 'am') {
      this.langSignal.set(res.user.preferredLanguage);
      localStorage.setItem(LANG_KEY, res.user.preferredLanguage);
      this.translate.use(res.user.preferredLanguage);
    }
  }

  private updateStoredUser(user: UserProfile): void {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
    this.userSignal.set(user);
  }

  private loadStoredUser(): UserProfile | null {
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      return null;
    }
  }

  private loadStoredLanguage(): 'en' | 'am' {
    const stored = localStorage.getItem(LANG_KEY);
    return stored === 'am' ? 'am' : 'en';
  }
}
