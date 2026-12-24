import { Component, inject } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { PASSWORD_HINT, PASSWORD_RULES, PHONE_HINT, PHONE_RULES } from '../../../shared/ui/user-rules';

const matches = (control: AbstractControl): ValidationErrors | null =>
  control.value === control.parent?.get('newPassword')?.value ? null : { message: 'The two passwords are different.' };

@Component({ selector: 'app-my-profile', standalone: true, imports: [ReactiveFormsModule, FieldErrorComponent], templateUrl: './my-profile.component.html' })
export class MyProfileComponent {
  private readonly api = inject(CityApi);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly flash = inject(Flash);
  readonly auth = inject(AuthService);
  readonly phoneHint = PHONE_HINT;
  readonly passwordHint = PASSWORD_HINT;
  readonly details = this.fb.group({
    fullName: [this.auth.user()?.fullName ?? '', [Validators.required, Validators.maxLength(150)]],
    phoneNumber: [this.auth.user()?.phoneNumber ?? '', PHONE_RULES],
  });
  readonly password = this.fb.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', PASSWORD_RULES],
    confirmNewPassword: ['', [Validators.required, matches]],
  });
  busy: 'details' | 'password' | null = null;
  detailsError = '';
  passwordError = '';

  constructor() { this.password.controls.newPassword.valueChanges.subscribe(() => this.password.controls.confirmNewPassword.updateValueAndValidity()); }

  async saveDetails(): Promise<void> {
    this.details.markAllAsTouched();
    if (this.details.invalid || this.busy) return;
    this.busy = 'details';
    this.detailsError = '';
    try {
      this.auth.user.set(await this.api.updateProfile(this.details.getRawValue()));
      this.flash.show('Your details are saved.');
    } catch (error) { this.detailsError = describeError(error); } finally { this.busy = null; }
  }

  async savePassword(): Promise<void> {
    this.password.markAllAsTouched();
    if (this.password.invalid || this.busy) return;
    this.busy = 'password';
    this.passwordError = '';
    try {
      await this.api.changePassword(this.password.getRawValue());
      this.password.reset();
      this.flash.show('Your password is changed. Use the new one next time you sign in.');
    } catch (error) { this.passwordError = describeError(error); } finally { this.busy = null; }
  }
}
