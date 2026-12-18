import { HttpParams } from '@angular/common/http';

/** Convierte un objeto de filtros en query params, omitiendo valores vacíos. */
export function toParams(filter: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(filter)) {
    if (value !== null && value !== undefined && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}
