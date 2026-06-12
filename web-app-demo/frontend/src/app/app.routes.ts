import { Routes } from '@angular/router';
import { LoginComponent } from './components/login.component';
import { WelcomeComponent } from './components/welcome.component';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
    {
        path: '',
        redirectTo: '/login',
        pathMatch: 'full'
    },
    {
        path: 'login',
        component: LoginComponent
    },
    {
        path: 'welcome',
        component: WelcomeComponent,
        canActivate: [authGuard]
    },
    {
        path: '**',
        redirectTo: '/login'
    }
];
