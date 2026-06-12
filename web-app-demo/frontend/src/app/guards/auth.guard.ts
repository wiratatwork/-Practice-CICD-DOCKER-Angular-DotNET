import { Injectable, inject } from '@angular/core';
import { Router, CanActivateFn, ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { AuthService } from '../services/auth';

@Injectable({
    providedIn: 'root'
})
export class AuthGuardService {
    private authService = inject(AuthService);
    private router = inject(Router);

    canActivate(): boolean {
        if (this.authService.isAuthenticated()) {
            return true;
        }

        // Clear any stale data and navigate to login
        this.router.navigate(['/login'], { replaceUrl: true });
        return false;
    }
}

export const authGuard: CanActivateFn = (
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
) => {
    const authGuardService = inject(AuthGuardService);
    return authGuardService.canActivate();
};
