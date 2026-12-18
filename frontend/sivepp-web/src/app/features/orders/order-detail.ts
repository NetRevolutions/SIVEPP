import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { orderStatusLabel, OrderDetail } from '../../core/api/models';
import { OrderApi } from '../../core/api/order-api';

@Component({
  selector: 'app-order-detail',
  imports: [CurrencyPipe, DatePipe, RouterLink, MatCardModule, MatTableModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  templateUrl: './order-detail.html',
})
export class OrderDetailPage implements OnInit {
  private readonly api = inject(OrderApi);

  readonly id = input.required<string>();
  protected readonly order = signal<OrderDetail | null>(null);
  protected readonly loading = signal(false);
  protected readonly statusLabel = orderStatusLabel;
  protected readonly columns = ['product', 'quantity', 'unitPrice', 'subtotal'];

  ngOnInit(): void {
    this.loading.set(true);
    this.api
      .get(+this.id())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((o) => this.order.set(o));
  }
}
