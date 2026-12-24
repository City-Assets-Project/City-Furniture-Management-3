import { DestroyRef, Directive, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Query } from '../../core/api/city-api';
import { Page } from '../maintenance/maintenance-models';
import { Loader } from './loader';

/** A filtered, paged list. Filters and page live in the URL, so Back, reload and shared links keep them. */
@Directive()
export abstract class ListPage<T> implements OnInit {
  abstract readonly filters: FormGroup<Record<string, FormControl<string>>>;
  protected abstract fetch(query: Query): Promise<Page<T>>;

  protected readonly route = inject(ActivatedRoute);
  protected readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private page = 1;
  readonly list = new Loader<Page<T>>(() => this.fetch({ ...this.filters.getRawValue(), page: this.page, pageSize: 20 }));

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      for (const [key, control] of Object.entries(this.filters.controls)) control.reset(params.get(key) ?? control.defaultValue);
      this.page = Math.max(1, Math.trunc(Number(params.get('page'))) || 1);
      void this.list.load();
    });
  }

  apply(): void { this.go(1); }

  reset(): void {
    this.filters.reset();
    this.go(1);
  }

  go(page: number): void {
    const queryParams: Record<string, string | number> = {};
    for (const [key, control] of Object.entries(this.filters.controls)) if (control.value !== control.defaultValue) queryParams[key] = control.value.trim();
    if (page > 1) queryParams['page'] = page;
    const target = this.router.createUrlTree([], { relativeTo: this.route, queryParams });
    // Same URL: the router would do nothing, but pressing Filter again should refresh the list.
    if (this.router.serializeUrl(target) === this.router.url) void this.list.load();
    else void this.router.navigateByUrl(target);
  }
}
