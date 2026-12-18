import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged, finalize } from 'rxjs';
import { CategoryApi } from '../../core/api/category-api';
import { Category, Product } from '../../core/api/models';
import { ProductApi } from '../../core/api/product-api';
import { AuthService } from '../../core/auth/auth-service';

type StatusFilter = 'active' | 'inactive' | 'all';

@Component({
  selector: 'app-product-list',
  imports: [CurrencyPipe, FormsModule, ReactiveFormsModule, RouterLink, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './product-list.html',
})
export class ProductList implements OnInit {
  private readonly productApi = inject(ProductApi);
  private readonly categoryApi = inject(CategoryApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  protected readonly products = signal<Product[]>([]);
  protected readonly categories = signal<Category[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(false);

  // Estado de filtros y paginación.
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly categoryId = signal<number | null>(null);
  protected readonly status = signal<StatusFilter>('active');
  protected readonly page = signal(1);
  protected readonly pageSize = signal(10);

  protected readonly columns = ['name', 'category', 'price', 'stock', 'status', 'actions'];

  ngOnInit(): void {
    this.categoryApi.list(true).subscribe((data) => this.categories.set(data));

    // Búsqueda por nombre con espera de 400 ms para no consultar la API en cada tecla.
    this.search.valueChanges
      .pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.applyFilters());

    this.load();
  }

  protected applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  protected onPage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.load();
  }

  protected clearFilters(): void {
    this.search.setValue('', { emitEvent: false });
    this.categoryId.set(null);
    this.status.set('active');
    this.applyFilters();
  }

  private load(): void {
    const status = this.status();
    this.loading.set(true);
    this.productApi
      .search({
        search: this.search.value.trim(),
        categoryId: this.categoryId(),
        isActive: status === 'all' ? null : status === 'active',
        page: this.page(),
        pageSize: this.pageSize(),
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((result) => {
        this.products.set(result.items);
        this.totalCount.set(result.totalCount);
      });
  }
}
