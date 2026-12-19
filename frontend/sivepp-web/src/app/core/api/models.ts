// Contratos de la API principal (espejo de los DTOs del backend).

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AuditInfo {
  createdAt: string;
  createdBy: string;
  updatedAt: string | null;
  updatedBy: string | null;
}

export interface Category extends AuditInfo {
  id: number;
  name: string;
  isActive: boolean;
}

export interface Product extends AuditInfo {
  id: number;
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
  /** Versión del registro; se devuelve al editar para detectar cambios simultáneos. */
  version: string;
}

export interface SaveProductRequest {
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number;
}

export interface UpdateProductRequest extends SaveProductRequest {
  version: string;
}

export interface ProductFilter {
  search?: string;
  categoryId?: number | null;
  isActive?: boolean | null;
  page: number;
  pageSize: number;
}

export type OrderStatus = 'Registered' | 'Cancelled';

const ORDER_STATUS_LABELS: Record<OrderStatus, string> = {
  Registered: 'Registrada',
  Cancelled: 'Anulada',
};

/** Texto en español del estado de una orden. */
export function orderStatusLabel(status: string): string {
  return ORDER_STATUS_LABELS[status as OrderStatus] ?? status;
}

export interface OrderSummary {
  id: number;
  orderDate: string;
  status: OrderStatus;
  total: number;
  itemsCount: number;
  createdBy: string;
}

export interface OrderItem {
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface OrderDetail {
  id: number;
  orderDate: string;
  status: OrderStatus;
  total: number;
  createdBy: string;
  items: OrderItem[];
}

export interface CreateOrderRequest {
  items: { productId: number; quantity: number }[];
}

export interface OrderFilter {
  fromDate?: string | null;
  toDate?: string | null;
  status?: OrderStatus | null;
  page: number;
  pageSize: number;
}

/** Error de negocio devuelto por el servicio interno (dentro de ProblemDetails.errors). */
export interface OrderValidationError {
  code: string;
  message: string;
  productId: number | null;
}
