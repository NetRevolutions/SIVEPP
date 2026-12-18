import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { filter, finalize, switchMap } from 'rxjs';
import { Product } from '../../core/api/models';
import { ProductApi } from '../../core/api/product-api';
import { AuthService } from '../../core/auth/auth-service';
import { Notifier } from '../../core/ui/notifier';
import { ConfirmDialog } from '../../shared/confirm-dialog';

@Component({
  selector: 'app-product-detail',
  imports: [CurrencyPipe, DatePipe, RouterLink, MatCardModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  templateUrl: './product-detail.html',
})
export class ProductDetail implements OnInit {
  private readonly api = inject(ProductApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  protected readonly auth = inject(AuthService);

  readonly id = input.required<string>();
  protected readonly product = signal<Product | null>(null);
  protected readonly loading = signal(false);

  ngOnInit(): void {
    this.load();
  }

  protected toggleActive(product: Product): void {
    const activate = !product.isActive;
    this.dialog
      .open(ConfirmDialog, {
        data: {
          title: activate ? 'Activar producto' : 'Desactivar producto',
          message: activate
            ? `¿Activar "${product.name}"? Su categoría debe estar activa.`
            : `¿Desactivar "${product.name}"? Ya no podrá incluirse en nuevas órdenes.`,
          confirmText: activate ? 'Activar' : 'Desactivar',
        },
      })
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.setActive(product.id, activate)),
      )
      .subscribe(() => {
        this.notifier.success(activate ? 'Producto activado.' : 'Producto desactivado.');
        this.load();
      });
  }

  private load(): void {
    this.loading.set(true);
    this.api
      .get(+this.id())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((p) => this.product.set(p));
  }
}
