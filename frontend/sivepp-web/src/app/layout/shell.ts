import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth-service';

/** Estructura principal: barra superior, menú lateral y contenido. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatToolbarModule, MatSidenavModule, MatListModule, MatIconModule, MatButtonModule],
  templateUrl: './shell.html',
})
export class Shell {
  protected readonly auth = inject(AuthService);

  protected readonly menu = [
    { path: '/products', icon: 'inventory_2', label: 'Productos' },
    { path: '/categories', icon: 'category', label: 'Categorías' },
    { path: '/orders/new', icon: 'add_shopping_cart', label: 'Nueva orden' },
    { path: '/orders', icon: 'receipt_long', label: 'Órdenes' },
  ];
}
