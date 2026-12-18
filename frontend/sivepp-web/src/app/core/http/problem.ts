import { HttpErrorResponse } from '@angular/common/http';
import { OrderValidationError } from '../api/models';

/**
 * Extrae un mensaje legible de una respuesta de error de la API (ProblemDetails, RFC 7807).
 */
export function problemMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Ocurrió un error inesperado.';
  }

  if (error.status === 0) {
    return 'No se pudo conectar con el servidor. Verifica que la API esté en ejecución.';
  }

  const body = error.error;
  if (body?.errors && !Array.isArray(body.errors)) {
    // ValidationProblemDetails: { errors: { Campo: ["mensaje"] } }
    return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
  }

  return body?.detail ?? body?.title ?? `Error ${error.status}`;
}

/** Errores de negocio de una orden rechazada por el servicio interno (HTTP 422). */
export function orderValidationErrors(error: unknown): OrderValidationError[] {
  if (error instanceof HttpErrorResponse && error.status === 422 && Array.isArray(error.error?.errors)) {
    return error.error.errors as OrderValidationError[];
  }
  return [];
}
