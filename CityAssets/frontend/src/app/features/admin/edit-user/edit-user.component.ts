import { Component, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { ROLES } from '../../../core/api/models';
import { Confirm } from '../../../shared/ui/confirm';
import { Flash } from '../../../shared/ui/flash';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';

type Section = 'role' | 'specialties' | 'status';

@Component({ selector: 'app-edit-user', standalone: true, imports: [DatePipe, ReactiveFormsModule, RouterLink, LoadStateComponent], templateUrl: './edit-user.component.html' })
export class EditUserComponent {
  private readonly api = inject(CityApi);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(Confirm);
  private readonly flash = inject(Flash);
  private readonly id = Number(inject(ActivatedRoute).snapshot.queryParamMap.get('id'));
  readonly roles = ROLES;
  readonly form = inject(FormBuilder).nonNullable.group({ role: ['', Validators.required], districtId: [null as number | null] });
  /** Asset types this technician repairs. */
  chosen = new Set<number>();
  busy: Section | null = null;
  errors: Partial<Record<Section, string>> = {};

  readonly state = new Loader(async () => {
    const [user, districts, types] = await Promise.all([this.api.user(this.id), this.api.districts(), this.api.assetTypes()]);
    const specialties = user.role === 'Technician' ? await this.api.specialties(this.id) : [];
    this.form.reset({ role: user.role, districtId: user.districtId });
    this.chosen = new Set(specialties.map(item => item.assetTypeId));
    return { user, districts, types };
  });
  readonly isMe = computed(() => this.state.data()?.user.id === this.auth.user()?.id);

  constructor() { void this.state.load(); }

  async saveRole(): Promise<void> {
    const user = this.state.data()?.user;
    if (!user || this.busy) return;
    const { role, districtId } = this.form.getRawValue();
    if (role === 'Inspector' && !districtId) { this.errors.role = 'Choose a district for the inspector.'; return; }
    if (role !== user.role && !(await this.confirm.ask({
      title: `Make ${user.fullName} ${role === 'Technician' ? 'a' : 'an'} ${role.toLowerCase()}?`,
      body: `Their pages and permissions change at once and they must sign in again.${user.role === 'Technician' ? ' Their repair specialties are removed.' : ''}`,
      action: 'Change role',
    }))) return;
    await this.run('role', 'The role and district are saved.', () => this.api.changeRole(user.id, { role, districtId }));
  }

  toggle(typeId: number, checked: boolean): void {
    if (checked) this.chosen.add(typeId);
    else this.chosen.delete(typeId);
  }

  async saveSpecialties(): Promise<void> {
    if (!this.busy) await this.run('specialties', 'The specialties are saved.', () => this.api.setSpecialties(this.id, [...this.chosen]));
  }

  async setActive(isActive: boolean): Promise<void> {
    const user = this.state.data()?.user;
    if (!user || this.busy) return;
    if (!isActive && !(await this.confirm.ask({
      title: `Deactivate ${user.fullName}?`, action: 'Deactivate account', danger: true,
      body: 'They are signed out at once and cannot sign in. Their history stays, and you can activate the account again.',
    }))) return;
    await this.run('status', isActive ? 'The account is active again.' : 'The account is deactivated.', () => this.api.setActive(user.id, isActive));
  }

  private async run(section: Section, done: string, action: () => Promise<unknown>): Promise<void> {
    this.busy = section;
    this.errors = {};
    try {
      await action();
      await this.state.load();
      this.flash.show(done);
    } catch (error) { this.errors[section] = describeError(error); } finally { this.busy = null; }
  }
}
