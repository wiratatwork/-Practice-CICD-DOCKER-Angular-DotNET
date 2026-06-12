import { HttpInterceptorFn, HttpRequest, HttpHandlerFn, HttpEvent, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, filter, take, switchMap } from 'rxjs/operators';
import { TokenService } from '../services/token.service';

const AUTH_SKIP_URLS = ['/api/auth/refresh', '/api/auth/login'];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
    const tokenService = inject(TokenService);
    const httpClient = inject(HttpClient);
    const token = tokenService.getAccessToken();

    // Skip interceptor for auth-related calls to avoid circularity
    if (AUTH_SKIP_URLS.some(url => req.url.includes(url))) {
        return next(req);
    }

    let authReq = req;
    if (token) {
        authReq = addToken(req, token);
    }

    return next(authReq).pipe(
        catchError((error) => {
            if (error instanceof HttpErrorResponse && error.status === 401) {
                return handle401Error(authReq, next, tokenService, httpClient);
            } else {
                return throwError(() => error);
            }
        })
    );
};

function addToken(req: HttpRequest<any>, token: string): HttpRequest<any> {
    return req.clone({
        setHeaders: {
            Authorization: `Bearer ${token}`
        }
    });
}

interface RefreshResponse {
    success: boolean;
    accessToken?: string;
    refreshToken?: string;
}

function handle401Error(req: HttpRequest<any>, next: HttpHandlerFn, tokenService: TokenService, httpClient: HttpClient): Observable<HttpEvent<any>> {
    if (!tokenService.isRefreshing) {
        tokenService.isRefreshing = true;
        tokenService.refreshTokenSubject.next(null);

        const refreshToken = tokenService.getRefreshToken();
        if (!refreshToken) {
            tokenService.isRefreshing = false;
            tokenService.clearTokens();
            return throwError(() => new Error('No refresh token available'));
        }

        return httpClient.post<RefreshResponse>(`https://localhost:7245/api/auth/refresh`, { refreshToken }).pipe(
            switchMap((response) => {
                tokenService.isRefreshing = false;
                if (response.success && response.accessToken) {
                    tokenService.storeTokens(response.accessToken, response.refreshToken || '');
                    tokenService.refreshTokenSubject.next(response.accessToken);
                    return next(addToken(req, response.accessToken));
                }
                tokenService.clearTokens();
                tokenService.refreshTokenSubject.next('');
                return throwError(() => new Error('Refresh token invalid'));
            }),
            catchError((err) => {
                tokenService.isRefreshing = false;
                tokenService.clearTokens();
                tokenService.refreshTokenSubject.next('');
                return throwError(() => err);
            })
        );
    } else {
        return tokenService.refreshTokenSubject.pipe(
            filter((token) => token !== null),
            take(1),
            switchMap((token) => {
                if (!token) {
                    return throwError(() => new Error('Refresh failed'));
                }
                return next(addToken(req, token));
            })
        );
    }
}
