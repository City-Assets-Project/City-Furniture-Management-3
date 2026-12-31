import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CityApi, Query } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { Asset } from '../../../core/api/models';
import { Page } from '../../../shared/maintenance/maintenance-models';
import { download, readBlobError } from '../../../shared/ui/download';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { Loader } from '../../../shared/ui/loader';
import { PagerComponent } from '../../../shared/ui/pager.component';

/** The API prints at most this many labels in one file. */
const MAX = 120;

@Component({ selector: 'app-qr-labels', standalone: true, imports: [ReactiveFormsModule, LoadStateComponent, PagerComponent], templateUrl: './qr-labels.component.html' })
export class QrLabelsComponent extends ListPage<Asset> {
  private readonly api = inject(CityApi);
  readonly max = MAX;
  readonly options = new Loader(async () => {
    const [types, districts] = await Promise.all([this.api.assetTypes(), this.api.districts()]);
    return { types, districts };
  });
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ search: '', assetTypeId: '', districtId: '' });
  /** Kept while the user moves between pages and filters. */
  readonly chosen = new Map<number, string>();
  private presetLabel: string | null = null;
  busy = false;
  error = '';

  constructor() { super(); void this.options.load(); }
  protected async fetch(query: Query): Promise<Page<Asset>> {
    const preset = this.route.snapshot.queryParamMap.get('label');
    const page = await this.api.assets(query);
    if (preset === this.route.snapshot.queryParamMap.get('label') && preset !== this.presetLabel) {
      this.presetLabel = preset;
      const asset = page.items.find(item => item.id === Number(preset) && item.status !== 'Removed');
      if (asset) this.toggle(asset, true);
    }
    return page;
  }

  toggle(asset: Asset, checked: boolean): void { if (checked) this.chosen.set(asset.id, asset.code); else this.chosen.delete(asset.id); }
  allChosen(items: Asset[]): boolean { return items.every(asset => this.chosen.has(asset.id)); }
  someChosen(items: Asset[]): boolean { return items.some(asset => this.chosen.has(asset.id)); }
  toggleAll(items: Asset[], checked: boolean): void { items.forEach(asset => this.toggle(asset, checked)); }

  async print(): Promise<void> {
    if (!this.chosen.size || this.chosen.size > MAX || this.busy) return;
    this.busy = true;
    this.error = '';
    try { download(await this.api.assetLabels([...this.chosen.keys()]), 'asset-labels.pdf'); }
    catch (error) { this.error = describeError(await readBlobError(error)); } finally { this.busy = false; }
  }
}
