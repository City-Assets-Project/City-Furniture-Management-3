import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CityApi, Query } from '../../../core/api/city-api';
import { ROLES, User } from '../../../core/api/models';
import { Page } from '../../../shared/maintenance/maintenance-models';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { PagerComponent } from '../../../shared/ui/pager.component';

@Component({ selector: 'app-users-list', standalone: true, imports: [ReactiveFormsModule, RouterLink, LoadStateComponent, PagerComponent], templateUrl: './users-list.component.html' })
export class UsersListComponent extends ListPage<User> {
  private readonly api = inject(CityApi);
  readonly roles = ROLES;
  readonly districts = new Loader(() => this.api.districts());
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ search: '', role: '', districtId: '', isActive: '' });
  constructor() { super(); void this.districts.load(); }
  protected fetch(query: Query): Promise<Page<User>> { return this.api.users(query); }
}
