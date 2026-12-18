import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { finalize } from 'rxjs';
import { CategoryApi } from '../../core/api/category-api';
import { Category } from '../../core/api/models';

/** Crear o renombrar una categoría. Recibe la categoría a editar o null para crear. */
@Component({
  selector: 'app-category-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ category ? 'Editar categoría' : 'Nueva categoría' }}</h2>
    <mat-dialog-content>
      <mat-form-field class="full-width">
        <mat-label>Nombre</mat-label>
        <input matInput [formControl]="name" maxlength="100" (keydown.enter)="save()" />
        @if (name.hasError('required')) {
          <mat-error>El nombre es obligatorio.</mat-error>
        }
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancelar</button>
      <button mat-flat-button (click)="save()" [disabled]="saving()">Guardar</button>
    </mat-dialog-actions>
  `,
})
export class CategoryDialog {
  private readonly api = inject(CategoryApi);
  private readonly dialogRef = inject(MatDialogRef<CategoryDialog, boolean>);
  protected readonly category = inject<Category | null>(MAT_DIALOG_DATA);

  protected readonly saving = signal(false);
  protected readonly name = new FormControl(this.category?.name ?? '', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(100)],
  });

  protected save(): void {
    if (this.name.invalid) {
      this.name.markAsTouched();
      return;
    }

    this.saving.set(true);
    const request = this.category
      ? this.api.update(this.category.id, this.name.value.trim())
      : this.api.create(this.name.value.trim());
    request.pipe(finalize(() => this.saving.set(false))).subscribe(() => this.dialogRef.close(true));
  }
}
