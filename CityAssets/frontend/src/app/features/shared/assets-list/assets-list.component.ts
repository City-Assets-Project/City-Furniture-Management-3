import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Asset, AssetsApiService } from '../../../core/assets-api.service';
import { WorkspacePage } from '../../../shared/workspace-page';

@Component({
  selector: 'app-assets-list',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './assets-list.component.html',
})
export class AssetsListComponent extends WorkspacePage implements OnInit {
  readonly pageKey = 'assets-list';
  private readonly assetsApi = inject(AssetsApiService);

  apiAssets: Asset[] = [];
  apiTotalCount = 0;
  apiPage = 1;
  apiPageSize = 20;
  apiLoading = false;
  apiError = '';

  get apiTotalPages(): number {
    return Math.max(1, Math.ceil(this.apiTotalCount / this.apiPageSize));
  }

  override ngOnInit(): void {
    super.ngOnInit();
    this.loadApiAssets();
  }

  loadApiAssets(): void {
    this.apiLoading = true;
    this.apiError = '';

    const search = this.filter?.trim() || undefined;

    this.assetsApi
      .list({
        search,
        page: this.apiPage,
        pageSize: this.apiPageSize,
      })
      .subscribe({
        next: (res) => {
          this.apiAssets = res.items;
          this.apiTotalCount = res.totalCount;
          this.apiLoading = false;
        },
        error: (err) => {
          this.apiLoading = false;
          this.apiError = err?.error?.message ?? 'Failed to load assets from API.';
        },
      });
  }
}