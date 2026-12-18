import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { filter, finalize, switchMap } from 'rxjs';
import { CategoryApi } from '../../core/api/category-api';
import { Category } from '../../core/api/models';
import { AuthService } from '../../core/auth/auth-service';
import { Notifier } from '../../core/ui/notifier';
import { ConfirmDialog } from '../../shared/confirm-dialog';
import { CategoryDialog } from './category-dialog';

@Component({
  selector: 'app-category-list',
  imports: [DatePipe, FormsModule, MatTableModule, MatButtonModule, MatIconModule, MatChipsModule, MatSlideToggleModule, MatProgressBarModule, MatTooltipModule],
  templateUrl: './category-list.html',
})
export class CategoryList implements OnInit {
  private readonly api = inject(CategoryApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  protected readonly auth = inject(AuthService);

  protected readonly categories = signal<Category[]>([]);
  protected readonly loading = signal(false);
  protected readonly includeInactive = signal(true);
  protected readonly columns = ['name', 'status', 'audit', 'actions'];

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.api
      .list(this.includeInactive())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((data) => this.categories.set(data));
  }

  protected openDialog(category: Category | null = null): void {
    this.dialog
      .open(CategoryDialog, { data: category, width: '420px' })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => {
        this.notifier.success(category ? 'Categoría actualizada.' : 'Categoría creada.');
        this.load();
      });
  }

  protected toggleActive(category: Category): void {
    const activate = !category.isActive;
    this.dialog
      .open(ConfirmDialog, {
        data: {
          title: activate ? 'Activar categoría' : 'Desactivar categoría',
          message: activate
            ? `¿Activar la categoría "${category.name}"?`
            : `¿Desactivar la categoría "${category.name}"? Solo es posible si no tiene productos activos.`,
          confirmText: activate ? 'Activar' : 'Desactivar',
        },
      })
      .afterClosed()
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.setActive(category.id, activate)),
      )
      .subscribe(() => {
        this.notifier.success(activate ? 'Categoría activada.' : 'Categoría desactivada.');
        this.load();
      });
  }
}
