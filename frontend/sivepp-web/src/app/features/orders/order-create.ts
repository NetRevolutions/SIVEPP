import { CurrencyPipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormGroupDirective, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { OrderValidationError, Product } from '../../core/api/models';
import { OrderApi } from '../../core/api/order-api';
import { ProductApi } from '../../core/api/product-api';
import { orderValidationErrors } from '../../core/http/problem';
import { Notifier } from '../../core/ui/notifier';

interface OrderLine {
  product: Product;
  quantity: number;
}

/**
 * Registro de órdenes. Los importes que se muestran son referenciales:
 * el total definitivo lo calcula el backend (servicio interno) al registrar.
 */
@Component({
  selector: 'app-order-create',
  imports: [CurrencyPipe, ReactiveFormsModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatTableModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './order-create.html',
})
export class OrderCreate implements OnInit {
  private readonly productApi = inject(ProductApi);
  private readonly orderApi = inject(OrderApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  protected readonly products = signal<Product[]>([]);
  protected readonly lines = signal<OrderLine[]>([]);
  protected readonly errors = signal<OrderValidationError[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly columns = ['product', 'quantity', 'price', 'subtotal', 'actions'];

  protected readonly addForm = inject(NonNullableFormBuilder).group({
    productId: [0, [Validators.required, Validators.min(1)]],
    quantity: [1, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
  });

  private readonly selectedProductId = toSignal(this.addForm.controls.productId.valueChanges, { initialValue: 0 });
  protected readonly selectedProduct = computed(() => this.products().find((p) => p.id === this.selectedProductId()));
  protected readonly estimatedTotal = computed(() =>
    this.lines().reduce((sum, line) => sum + line.product.price * line.quantity, 0),
  );

  ngOnInit(): void {
    this.loading.set(true);
    this.productApi
      .search({ isActive: true, page: 1, pageSize: 100 })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((result) => this.products.set(result.items));
  }

  protected addLine(formRef: FormGroupDirective): void {
    const product = this.selectedProduct();
    if (this.addForm.invalid || !product) {
      this.addForm.markAllAsTouched();
      return;
    }

    const quantity = this.addForm.controls.quantity.value;
    // Si el producto ya está en la orden, se acumula la cantidad en la misma línea.
    this.lines.update((lines) =>
      lines.some((l) => l.product.id === product.id)
        ? lines.map((l) => (l.product.id === product.id ? { ...l, quantity: l.quantity + quantity } : l))
        : [...lines, { product, quantity }],
    );
    // resetForm (y no solo reset) limpia también el estado "enviado", para no mostrar errores vacíos.
    formRef.resetForm({ productId: 0, quantity: 1 });
    this.errors.set([]);
  }

  protected updateQuantity(productId: number, value: string): void {
    const quantity = Number(value);
    this.lines.update((lines) => lines.map((l) => (l.product.id === productId ? { ...l, quantity } : l)));
  }

  protected removeLine(productId: number): void {
    this.lines.update((lines) => lines.filter((l) => l.product.id !== productId));
  }

  protected submit(): void {
    this.errors.set([]);
    this.saving.set(true);
    this.orderApi
      .create({ items: this.lines().map((l) => ({ productId: l.product.id, quantity: l.quantity })) })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (order) => {
          this.notifier.success(`Orden #${order.id} registrada correctamente.`);
          void this.router.navigate(['/orders', order.id]);
        },
        error: (error) => this.errors.set(orderValidationErrors(error)),
      });
  }
}
