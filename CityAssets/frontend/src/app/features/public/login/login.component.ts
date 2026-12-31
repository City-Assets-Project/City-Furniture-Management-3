import { Component, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { describeError } from '../../../core/api/api-error';
import { safeReturnUrl } from '../../../shared/maintenance/maintenance-rules';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';

@Component({ selector: 'app-login', standalone: true, imports: [ReactiveFormsModule, RouterLink, FieldErrorComponent], templateUrl: './login.component.html' })
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly params = inject(ActivatedRoute).snapshot.queryParamMap;
  readonly expired = this.params.has('expired');
  readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  showPassword = false;
  busy = false;
  error = '';

  async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy) return;
    this.busy = true;
    this.error = '';
    try {
      const { email, password } = this.form.getRawValue();
      await this.auth.login(email, password);
      // Everyone starts on the dashboard of their role, or on the page they first asked for.
      await this.router.navigateByUrl(safeReturnUrl(this.params.get('returnUrl')));
    } catch (error) {
      this.error = this.explain(error);
      this.form.controls.password.reset();
    } finally {
      this.busy = false;
    }
  }

  private explain(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 401) return 'The email or password is not correct.';
    if (error instanceof HttpErrorResponse && error.status === 403) return 'This account is deactivated. Ask an administrator to turn it on again.';
    return describeError(error);
  }
}
