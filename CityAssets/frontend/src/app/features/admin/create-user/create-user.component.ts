import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { ROLES } from '../../../core/api/models';
import { FieldErrorComponent } from '../../../shared/ui/field-error.component';
import { Flash } from '../../../shared/ui/flash';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { PASSWORD_HINT, PASSWORD_RULES, PHONE_HINT, PHONE_RULES } from '../../../shared/ui/user-rules';

@Component({ selector: 'app-create-user', standalone: true, imports: [ReactiveFormsModule, RouterLink, FieldErrorComponent, LoadStateComponent], templateUrl: './create-user.component.html' })
export class CreateUserComponent {
  private readonly api = inject(CityApi);
  private readonly router = inject(Router);
  private readonly flash = inject(Flash);
  readonly roles = ROLES;
  readonly phoneHint = PHONE_HINT;
  readonly passwordHint = PASSWORD_HINT;
  readonly districts = new Loader(() => this.api.districts());
  readonly form = inject(FormBuilder).nonNullable.group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    phoneNumber: ['', PHONE_RULES],
    role: ['', Validators.required],
    districtId: [null as number | null],
    password: ['', PASSWORD_RULES],
  });
  busy = false;
  error = '';

  constructor() {
    void this.districts.load();
    this.form.controls.role.valueChanges.subscribe(role => {
      // An inspector always works in one district.
      const district = this.form.controls.districtId;
      district.setValidators(role === 'Inspector' ? Validators.required : null);
      district.updateValueAndValidity();
    });
  }

  async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy) return;
    this.busy = true;
    this.error = '';
    try {
      const user = await this.api.createUser(this.form.getRawValue());
      const technician = user.role === 'Technician';
      await this.router.navigate(technician ? ['/edit-user'] : ['/users-list'], technician ? { queryParams: { id: user.id } } : {});
      this.flash.show(technician ? `${user.fullName} can now sign in. Choose the asset types they repair, so you can assign work to them.` : `${user.fullName} can now sign in.`);
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
