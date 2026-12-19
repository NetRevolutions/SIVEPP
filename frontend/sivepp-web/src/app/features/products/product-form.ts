import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { CategoryApi } from '../../core/api/category-api';
import { Category, SaveProductRequest } from '../../core/api/models';
import { ProductApi } from '../../core/api/product-api';
import { Notifier } from '../../core/ui/notifier';

/** Formulario de creación y edición de productos (solo administradores). */
@Component({
  selector: 'app-product-form',
  imports: [ReactiveFormsModule, RouterLink, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  templateUrl: './product-form.html',
})
export class ProductForm implements OnInit {
  private readonly productApi = inject(ProductApi);
  private readonly categoryApi = inject(CategoryApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);

  /** Id de la ruta (products/:id/edit). Vacío al crear. */
  readonly id = input<string>();
  protected readonly isEdit = computed(() => !!this.id());

  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);

  /** Versión cargada al abrir el formulario; la API rechaza la edición (409) si ya cambió. */
  private version = '';

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    description: ['', Validators.maxLength(500)],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    categoryId: [0, [Validators.required, Validators.min(1)]],
  });

  ngOnInit(): void {
    this.categoryApi.list(true).subscribe((data) => this.categories.set(data));

    const id = this.id();
    if (id) {
      this.loading.set(true);
      this.productApi
        .get(+id)
        .pipe(finalize(() => this.loading.set(false)))
        .subscribe((p) => {
          this.version = p.version;
          this.form.setValue({
            name: p.name,
            description: p.description ?? '',
            price: p.price,
            stock: p.stock,
            categoryId: p.categoryId,
          });
        });
    }
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const request: SaveProductRequest = { ...value, name: value.name.trim(), description: value.description.trim() || null };
    const id = this.id();

    this.saving.set(true);
    (id ? this.productApi.update(+id, { ...request, version: this.version }) : this.productApi.create(request))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((product) => {
        this.notifier.success(id ? 'Producto actualizado.' : 'Producto creado.');
        void this.router.navigate(['/products', product.id]);
      });
  }
}
