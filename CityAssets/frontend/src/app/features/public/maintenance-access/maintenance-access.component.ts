import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MaintenanceAuth } from '../../../shared/maintenance/maintenance-auth';
import { describeError } from '../../../shared/maintenance/maintenance-api';
import { safeReturnUrl } from '../../../shared/maintenance/maintenance-rules';

@Component({ standalone: true, selector: 'app-maintenance-access', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['../../../shared/maintenance/maintenance.css'], templateUrl: './maintenance-access.component.html' })
export class MaintenanceAccessComponent {
  readonly auth = inject(MaintenanceAuth);
  private readonly router = inject(Router); private readonly route = inject(ActivatedRoute);
  readonly form = inject(FormBuilder).nonNullable.group({ email: ['', [Validators.required, Validators.email]], password: ['', Validators.required] });
  readonly denied = this.route.snapshot.queryParamMap.get('denied') === '1';
  busy = false; error = '';
  async submit(): Promise<void> {
    if (this.form.invalid || this.busy) return;
    this.busy = true; this.error = '';
    try { const {email,password} = this.form.getRawValue(); await this.auth.login(email,password); this.form.controls.password.reset('');
      await this.router.navigateByUrl(safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')));
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
