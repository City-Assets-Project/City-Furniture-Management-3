import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './login.component.html',
})
export class LoginComponent extends WorkspacePage {
  readonly pageKey = 'login';
  private readonly auth = inject(AuthService);
  private readonly loginRouter = inject(Router);

  email = '';
  password = '';
  submitting = false;
  apiError = '';

  loginWithApi(): void {
    if (!this.email.trim() || !this.password) {
      this.apiError = 'Enter your email and password.';
      return;
    }
    this.submitting = true;
    this.apiError = '';
    this.auth.login(this.email.trim(), this.password).subscribe({
      next: () => {
        this.submitting = false;
        void this.loginRouter.navigate(['/assets-list']);
      },
      error: (err) => {
        this.submitting = false;
        this.apiError = err?.error?.message ?? 'API login failed.';
      },
    });
  }
}