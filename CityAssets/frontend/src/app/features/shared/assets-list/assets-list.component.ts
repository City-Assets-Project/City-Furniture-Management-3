import { Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { CityApi, Query } from '../../../core/api/city-api';
import { Asset } from '../../../core/api/models';
import { Page } from '../../../shared/maintenance/maintenance-models';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { PagerComponent } from '../../../shared/ui/pager.component';

@Component({ selector: 'app-assets-list', standalone: true, imports: [DatePipe, ReactiveFormsModule, RouterLink, LabelPipe, LoadStateComponent, PagerComponent], templateUrl: './assets-list.component.html' })
export class AssetsListComponent extends ListPage<Asset> {
  private readonly api = inject(CityApi);
  readonly auth = inject(AuthService);
  readonly options = new Loader(async () => {
    const [types, districts] = await Promise.all([this.api.assetTypes(), this.api.districts()]);
    return { types, districts };
  });
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ search: '', assetTypeId: '', districtId: '', condition: '', status: '', sort: 'code-asc' });
  constructor() { super(); void this.options.load(); }

  mapFilters(): Query {
    const query = this.route.snapshot.queryParamMap;
    return { assetTypeId: query.get('assetTypeId'), districtId: query.get('districtId'), condition: query.get('condition') };
  }
  protected fetch({ sort, ...query }: Query): Promise<Page<Asset>> {
    const [sortBy, sortDir] = String(sort).split('-');
    return this.api.assets({ ...query, sortBy, sortDir });
  }
}
