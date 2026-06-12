import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, BehaviorSubject } from 'rxjs';
import { tap } from 'rxjs/operators';
import { TokenService } from './token.service';

export interface LoginRequest {
    email: string;
    password: string;
}

export interface AuthResponse {
    success: boolean;
    message: string;
    accessToken?: string;
    refreshToken?: string;
    user?: {
        id: string;
        email: string;
    };
}

export interface UserProfile {
    id: string;
    email: string;
}

@Injectable({
    providedIn: 'root'
})
export class AuthService {
    private httpClient = inject(HttpClient);
    private tokenService = inject(TokenService);
    private apiUrl = 'https://localhost:7245/api/auth';

    private currentUserSubject = new BehaviorSubject<UserProfile | null>(null);
    public currentUser$ = this.currentUserSubject.asObservable();

    constructor() {
        console.log('AuthService initialized');
        this.checkStoredToken();
    }

    private checkStoredToken(): void {
        const token = this.tokenService.getAccessToken();
        console.log('AuthService checkStoredToken - token exists:', !!token);
        if (token) {
            this.getCurrentUser().subscribe({
                next: (user) => {
                    console.log('AuthService checkStoredToken - user loaded:', user);
                    this.currentUserSubject.next(user);
                },
                error: (err) => {
                    console.error('AuthService checkStoredToken - error:', err);
                    this.logout();
                }
            });
        }
    }

    login(credentials: LoginRequest): Observable<AuthResponse> {
        return this.httpClient.post<AuthResponse>(`${this.apiUrl}/login`, credentials)
            .pipe(
                tap((response) => {
                    if (response.success && response.accessToken && response.refreshToken) {
                        this.tokenService.storeTokens(response.accessToken, response.refreshToken);
                        if (response.user) {
                            this.currentUserSubject.next(response.user);
                        }
                    }
                })
            );
    }

    refreshToken(): Observable<AuthResponse> {
        const refreshToken = this.tokenService.getRefreshToken();
        if (!refreshToken) {
            throw new Error('No refresh token available');
        }

        return this.httpClient.post<AuthResponse>(`${this.apiUrl}/refresh`, { refreshToken })
            .pipe(
                tap((response) => {
                    if (response.success && response.accessToken && response.refreshToken) {
                        this.tokenService.storeTokens(response.accessToken, response.refreshToken);
                    }
                })
            );
    }

    logout(): void {
        const refreshToken = this.tokenService.getRefreshToken();
        // Clear tokens immediately so the user is logged out right away
        this.clearTokens();

        if (refreshToken) {
            this.httpClient.post(`${this.apiUrl}/logout`, { refreshToken }).subscribe({
                error: (err) => {
                    // Ignore errors — tokens are already cleared locally
                    console.warn('Logout API error (tokens already cleared):', err.status);
                }
            });
        }
    }

    private clearTokens(): void {
        this.tokenService.clearTokens();
        this.currentUserSubject.next(null);
    }

    getCurrentUser(): Observable<UserProfile> {
        return this.httpClient.get<UserProfile>(`${this.apiUrl}/me`);
    }

    isAuthenticated(): boolean {
        return !!this.tokenService.getAccessToken();
    }
}
