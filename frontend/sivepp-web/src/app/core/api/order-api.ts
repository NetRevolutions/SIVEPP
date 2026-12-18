import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateOrderRequest, OrderDetail, OrderFilter, OrderSummary, PagedResult } from './models';
import { toParams } from './query-params';

@Injectable({ providedIn: 'root' })
export class OrderApi {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/orders';

  search(filter: OrderFilter): Observable<PagedResult<OrderSummary>> {
    return this.http.get<PagedResult<OrderSummary>>(this.url, { params: toParams(filter) });
  }

  get(id: number): Observable<OrderDetail> {
    return this.http.get<OrderDetail>(`${this.url}/${id}`);
  }

  /** Solo se envían productos y cantidades: precios y total los calcula el backend. */
  create(request: CreateOrderRequest): Observable<OrderDetail> {
    return this.http.post<OrderDetail>(this.url, request);
  }
}
