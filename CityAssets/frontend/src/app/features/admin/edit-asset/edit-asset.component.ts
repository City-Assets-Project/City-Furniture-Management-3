import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { AssetInput } from '../../../core/api/models';
import { Flash } from '../../../shared/ui/flash';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { AssetFormComponent } from '../asset-form/asset-form.component';

@Component({ selector: 'app-edit-asset', standalone: true, imports: [RouterLink, AssetFormComponent, LoadStateComponent], templateUrl: './edit-asset.component.html' })
export class EditAssetComponent {
  private readonly api = inject(CityApi);
  private readonly router = inject(Router);
  private readonly flash = inject(Flash);
  readonly id = Number(inject(ActivatedRoute).snapshot.queryParamMap.get('id'));
  readonly state = new Loader(() => this.api.asset(this.id));
  busy = false;
  error = '';

  constructor() { void this.state.load(); }

  async save(input: AssetInput): Promise<void> {
    this.busy = true;
    this.error = '';
    try {
      const asset = await this.api.saveAsset(this.id, input);
      await this.router.navigate(['/asset-details'], { queryParams: { id: asset.id } });
      this.flash.show(`${asset.code} is saved.`);
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
