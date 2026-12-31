import { Component, ElementRef, effect, input, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { BarController, BarElement, CategoryScale, Chart, Legend, LinearScale, LineController, LineElement, PointElement, Tooltip } from 'chart.js';
import { DamagedDistrict, DashboardMonth } from '../../../core/api/models';

Chart.register(BarController, BarElement, CategoryScale, Legend, LinearScale, LineController, LineElement, PointElement, Tooltip);

@Component({
  selector: 'app-dashboard-charts',
  standalone: true,
  imports: [DatePipe, RouterLink],
  templateUrl: './dashboard-charts.component.html',
})
export class DashboardChartsComponent {
  readonly monthly = input.required<DashboardMonth[]>();
  readonly districts = input.required<DamagedDistrict[]>();
  private readonly ordersCanvas = viewChild<ElementRef<HTMLCanvasElement>>('orders');
  private readonly damageCanvas = viewChild<ElementRef<HTMLCanvasElement>>('damage');

  constructor() {
    effect(onCleanup => {
      const orders = this.ordersCanvas()?.nativeElement;
      const damage = this.damageCanvas()?.nativeElement;
      if (!orders || !damage) return;
      const monthly = this.monthly();
      const districts = this.districts();
      const styles = getComputedStyle(orders);
      const color = (token: string) => styles.getPropertyValue(token).trim();
      const month = new Intl.DateTimeFormat('en', { month: 'short', year: '2-digit', timeZone: 'UTC' });
      const countScale = { beginAtZero: true, ticks: { precision: 0 } };

      const trend = new Chart(orders, {
        type: 'line',
        data: {
          labels: monthly.map(item => month.format(Date.UTC(item.year, item.month - 1, 1))),
          datasets: [
            { label: 'Opened', data: monthly.map(item => item.opened), borderColor: color('--status-open-ink'), backgroundColor: color('--status-open-ink'), borderDash: [5, 4], pointRadius: 3 },
            { label: 'Completed', data: monthly.map(item => item.completed), borderColor: color('--brand'), backgroundColor: color('--brand'), pointRadius: 3 },
          ],
        },
        options: { maintainAspectRatio: false, animation: false, scales: { y: countScale } },
      });
      const bars = new Chart(damage, {
        type: 'bar',
        data: { labels: districts.map(item => item.name), datasets: [
          { label: 'Damaged assets', data: districts.map(item => item.damaged), backgroundColor: color('--danger'), borderRadius: 3 },
        ] },
        options: { indexAxis: 'y', maintainAspectRatio: false, animation: false, plugins: { legend: { display: false } },
          scales: { x: countScale, y: { grid: { display: false } } } },
      });
      onCleanup(() => { trend.destroy(); bars.destroy(); });
    });
  }
}
