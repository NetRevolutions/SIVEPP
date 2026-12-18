import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { orderValidationErrors, problemMessage } from './problem';

describe('problemMessage', () => {
  it('une los mensajes de validación por campo (400)', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { Name: ['El nombre es obligatorio.'], Price: ['El precio debe ser mayor a cero.'] } },
    });
    expect(problemMessage(error)).toBe('El nombre es obligatorio. El precio debe ser mayor a cero.');
  });

  it('usa el detail de ProblemDetails para reglas de negocio (422)', () => {
    const error = new HttpErrorResponse({ status: 422, error: { title: 'Regla', detail: 'Tiene productos activos.' } });
    expect(problemMessage(error)).toBe('Tiene productos activos.');
  });

  it('informa cuando el servidor no responde (status 0)', () => {
    expect(problemMessage(new HttpErrorResponse({ status: 0 }))).toContain('No se pudo conectar');
  });
});

describe('orderValidationErrors', () => {
  it('extrae los errores de una orden rechazada', () => {
    const errors = [{ code: 'INSUFFICIENT_STOCK', message: 'Stock insuficiente', productId: 3 }];
    const error = new HttpErrorResponse({ status: 422, error: { errors } });
    expect(orderValidationErrors(error)).toEqual(errors);
  });

  it('devuelve lista vacía para otros errores', () => {
    expect(orderValidationErrors(new HttpErrorResponse({ status: 500 }))).toEqual([]);
  });
});
