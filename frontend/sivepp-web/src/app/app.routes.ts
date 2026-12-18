import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/auth/guards';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/login/login').then((m) => m.Login), title: 'Ingresar | SIVEPP' },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'products' },
      { path: 'products', loadComponent: () => import('./features/products/product-list').then((m) => m.ProductList), title: 'Productos | SIVEPP' },
      { path: 'products/new', canActivate: [adminGuard], loadComponent: () => import('./features/products/product-form').then((m) => m.ProductForm), title: 'Nuevo producto | SIVEPP' },
      { path: 'products/:id', loadComponent: () => import('./features/products/product-detail').then((m) => m.ProductDetail), title: 'Producto | SIVEPP' },
      { path: 'products/:id/edit', canActivate: [adminGuard], loadComponent: () => import('./features/products/product-form').then((m) => m.ProductForm), title: 'Editar producto | SIVEPP' },
      { path: 'categories', loadComponent: () => import('./features/categories/category-list').then((m) => m.CategoryList), title: 'Categorías | SIVEPP' },
      { path: 'orders', loadComponent: () => import('./features/orders/order-list').then((m) => m.OrderList), title: 'Órdenes | SIVEPP' },
      { path: 'orders/new', loadComponent: () => import('./features/orders/order-create').then((m) => m.OrderCreate), title: 'Nueva orden | SIVEPP' },
      { path: 'orders/:id', loadComponent: () => import('./features/orders/order-detail').then((m) => m.OrderDetailPage), title: 'Orden | SIVEPP' },
    ],
  },
  { path: '**', redirectTo: '' },
];
