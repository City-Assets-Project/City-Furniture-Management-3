import { Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CityApi, Query } from '../../../core/api/city-api';
import { describeError } from '../../../core/api/api-error';
import { AppNotification } from '../../../core/api/models';
import { UnreadService } from '../../../core/unread.service';
import { Page } from '../../../shared/maintenance/maintenance-models';
import { ListPage } from '../../../shared/ui/list-page';
import { LoadStateComponent } from '../../../shared/ui/load-state.component';
import { PagerComponent } from '../../../shared/ui/pager.component';

@Component({ selector: 'app-notifications', standalone: true, imports: [DatePipe, ReactiveFormsModule, LoadStateComponent, PagerComponent], templateUrl: './notifications.component.html' })
export class NotificationsComponent extends ListPage<AppNotification> {
  private readonly api = inject(CityApi);
  readonly unread = inject(UnreadService);
  readonly filters = inject(FormBuilder).nonNullable.group<Record<string, string>>({ unreadOnly: '' });
  error = '';
  protected fetch(query: Query): Promise<Page<AppNotification>> { return this.api.notifications(query); }

  async open(item: AppNotification): Promise<void> {
    this.error = '';
    try {
      if (!item.isRead) await this.api.markRead(item.id);
      // Links are paths inside this app, for example /work-orders/12.
      if (item.link && /^\/(?!\/)/.test(item.link)) await this.router.navigateByUrl(item.link);
      else await this.refresh();
    } catch (error) { this.error = describeError(error); }
  }

  async readAll(): Promise<void> {
    this.error = '';
    try { await this.api.markAllRead(); await this.refresh(); } catch (error) { this.error = describeError(error); }
  }

  private async refresh(): Promise<void> { await Promise.all([this.list.load(), this.unread.refresh()]); }
}
