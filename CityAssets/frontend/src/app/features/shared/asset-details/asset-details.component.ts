import { Component, computed, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { distinctUntilChanged, map } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { Asset } from '../../../core/api/models';
import { MaintenanceApi } from '../../../shared/maintenance/maintenance-api';
import { Confirm } from '../../../shared/ui/confirm';
import { Flash } from '../../../shared/ui/flash';
import { LabelPipe } from '../../../shared/ui/label.pipe';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { LocationMapComponent } from '../../../shared/ui/location-map.component';

@Component({ selector: 'app-asset-details', standalone: true, imports: [DatePipe, RouterLink, LabelPipe, LoadStateComponent, LocationMapComponent], templateUrl: './asset-details.component.html' })
export class AssetDetailsComponent {
  private readonly api = inject(CityApi);
  private readonly orders = inject(MaintenanceApi);
  private readonly confirm = inject(Confirm);
  private readonly flash = inject(Flash);
  private readonly route = inject(ActivatedRoute);
  readonly auth = inject(AuthService);
  private id = 0;
  readonly state = new Loader(() => {
    if (!Number.isSafeInteger(this.id) || this.id < 1) throw new Error('Choose an asset from the inventory or map.');
    return this.api.asset(this.id);
  });
  readonly history = new Loader(() => this.api.inspectionHistory(this.id));
  readonly inspectionId = toSignal(this.route.queryParamMap.pipe(map(params => Number(params.get('inspection')))), { initialValue: 0 });
  readonly inspections = computed(() => {
    const records = this.history.data();
    const id = this.inspectionId();
    return id ? records?.filter(record => record.id === id) : records;
  });
  readonly workOrders = new Loader(() => this.orders.orders(false, { assetId: this.id, pageSize: 20 }));
  busy = false;
  error = '';

  constructor() {
    this.route.queryParamMap.pipe(map(params => Number(params.get('id'))), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(id => {
        this.id = id;
        this.error = '';
        this.state.data.set(null);
        this.history.data.set(null);
        this.workOrders.data.set(null);
        void this.state.load();
        if (Number.isSafeInteger(id) && id > 0) {
          void this.history.load();
          void this.workOrders.load();
        }
      });
  }

  async retire(asset: Asset): Promise<void> {
    if (this.busy || !(await this.confirm.ask({
      title: `Retire ${asset.code}?`, action: 'Retire asset', danger: true,
      body: 'It leaves the inventory and the map, and it can never be used again. Its history stays.',
    })) || asset.id !== this.id) return;
    this.busy = true;
    this.error = '';
    try {
      await this.api.retireAsset(asset.id);
      if (asset.id === this.id) await this.state.load();
      this.flash.show(`${asset.code} is retired.`);
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
