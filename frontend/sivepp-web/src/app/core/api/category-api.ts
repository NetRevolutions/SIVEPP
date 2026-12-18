import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Category } from './models';

@Injectable({ providedIn: 'root' })
export class CategoryApi {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/categories';

  list(includeInactive = false): Observable<Category[]> {
    return this.http.get<Category[]>(this.url, { params: { includeInactive } });
  }

  create(name: string): Observable<Category> {
    return this.http.post<Category>(this.url, { name });
  }

  update(id: number, name: string): Observable<Category> {
    return this.http.put<Category>(`${this.url}/${id}`, { name });
  }

  setActive(id: number, active: boolean): Observable<void> {
    return this.http.patch<void>(`${this.url}/${id}/${active ? 'activate' : 'deactivate'}`, null);
  }
}
