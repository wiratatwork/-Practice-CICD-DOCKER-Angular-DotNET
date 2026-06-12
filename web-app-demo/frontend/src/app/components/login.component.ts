import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../services/auth';

@Component({
    selector: 'app-login',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule],
    templateUrl: './login.component.html',
    styleUrl: './login.component.css'
})
export class LoginComponent {
    private authService = inject(AuthService);
    private router = inject(Router);
    private formBuilder = inject(FormBuilder);

    loginForm: FormGroup;
    isLoading = false;
    errorMessage = '';
    loginFailed = false;

    constructor() {
        this.loginForm = this.formBuilder.group({
            email: ['', [Validators.required, Validators.email]],
            password: ['', [Validators.required, Validators.minLength(6)]]
        });
    }

    onSubmit(): void {
        if (this.loginForm.invalid) {
            return;
        }

        this.isLoading = true;
        this.errorMessage = '';
        this.loginFailed = false;

        this.authService.login(this.loginForm.value).subscribe({
            next: (response) => {
                if (response.success) {
                    this.router.navigate(['/welcome']);
                } else {
                    this.errorMessage = response.message;
                    this.markFormAsDirty();
                }
                this.isLoading = false;
            },
            error: (_err) => {
                this.errorMessage = 'Login failed. Invalid email or password.';
                this.loginFailed = true;
                this.isLoading = false;
            }
        });
    }

    private markFormAsDirty(): void {
        Object.keys(this.loginForm.controls).forEach(key => {
            this.loginForm.get(key)?.markAsDirty();
        });
    }

    get email() {
        return this.loginForm.get('email');
    }

    get password() {
        return this.loginForm.get('password');
    }
}
