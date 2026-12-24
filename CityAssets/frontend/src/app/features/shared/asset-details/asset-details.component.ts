import { Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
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
  readonly auth = inject(AuthService);
  private readonly id = Number(inject(ActivatedRoute).snapshot.queryParamMap.get('id'));
  readonly state = new Loader(() => this.api.asset(this.id));
  readonly history = new Loader(() => this.api.inspectionHistory(this.id));
  readonly workOrders = new Loader(() => this.orders.orders(false, { assetId: this.id, pageSize: 20 }));
  busy = false;
  error = '';

  constructor() { void this.state.load(); void this.history.load(); void this.workOrders.load(); }

  async retire(asset: Asset): Promise<void> {
    if (this.busy || !(await this.confirm.ask({
      title: `Retire ${asset.code}?`, action: 'Retire asset', danger: true,
      body: 'It leaves the inventory and the map, and it can never be used again. Its history stays.',
    }))) return;
    this.busy = true;
    this.error = '';
    try {
      await this.api.retireAsset(asset.id);
      await this.state.load();
      this.flash.show(`${asset.code} is retired.`);
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
