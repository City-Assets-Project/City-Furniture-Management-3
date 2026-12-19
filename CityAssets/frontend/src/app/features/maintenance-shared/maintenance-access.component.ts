import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MaintenanceAuth } from './maintenance-auth';
import { describeError } from './maintenance-api';
import { safeReturnUrl } from './maintenance-rules';

@Component({ standalone: true, selector: 'app-maintenance-access', imports: [CommonModule, ReactiveFormsModule, RouterLink],
  styleUrls: ['./maintenance.css'], template: `
  <section class="card maintenance"><p class="tag">MAINTENANCE · STAFF ACCESS</p><h1>Sign in to maintenance</h1>
  <p>This temporary access form lets the six maintenance screens be tested before the shared login is merged.</p>
  <p *ngIf="denied" class="notice">The previous account cannot open that screen. Sign in with the appropriate role.</p>
  <p *ngIf="auth.user() as user">Current account: {{user.fullName}} ({{user.role}}). <button type="button" (click)="auth.logout()">Sign out</button></p>
  <form [formGroup]="form" (ngSubmit)="submit()" class="form-grid">
    <label>Email<input type="email" formControlName="email" autocomplete="username"></label>
    <label>Password<input type="password" formControlName="password" autocomplete="current-password"></label>
    <button class="primary" [disabled]="busy || form.invalid">{{busy ? 'Signing in…' : 'Sign in'}}</button>
  </form><p class="error" role="alert" *ngIf="error">{{error}}</p></section>` })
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
