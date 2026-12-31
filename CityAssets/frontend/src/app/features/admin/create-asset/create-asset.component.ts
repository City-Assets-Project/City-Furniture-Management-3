import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CityApi } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { AssetInput } from '../../../core/api/models';
import { Flash } from '../../../shared/ui/flash';
import { AssetFormComponent } from '../asset-form/asset-form.component';

@Component({ selector: 'app-create-asset', standalone: true, imports: [AssetFormComponent, RouterLink], templateUrl: './create-asset.component.html' })
export class CreateAssetComponent {
  private readonly api = inject(CityApi);
  private readonly router = inject(Router);
  private readonly flash = inject(Flash);
  busy = false;
  error = '';

  async save(input: AssetInput): Promise<void> {
    this.busy = true;
    this.error = '';
    try {
      const asset = await this.api.saveAsset(null, input);
      await this.router.navigate(['/asset-details'], { queryParams: { id: asset.id } });
      this.flash.show(`${asset.code} is registered. Print its QR label next.`);
    } catch (error) { this.error = describeError(error); } finally { this.busy = false; }
  }
}
