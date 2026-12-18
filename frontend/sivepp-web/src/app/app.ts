import { Component, inject } from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {
  constructor() {
    // Los íconos usan la fuente "Material Symbols Outlined" (cargada en index.html).
    inject(MatIconRegistry).setDefaultFontSetClass('material-symbols-outlined');
  }
}
