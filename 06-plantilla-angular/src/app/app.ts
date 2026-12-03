// PARA USAR ESTE ARCHIVO
// Qué hace: componente raíz. Pinta el menú, el mensaje de NotificacionService y el <router-outlet>.
// Dónde va: src/app/ (lo arranca main.ts).
// VA CONECTADO CON: app.html (plantilla) y core/notificacion.service.ts (mensaje()).
import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { NotificacionService } from './core/notificacion.service';

@Component({
  selector: 'app-root',
  // SIN ESTO NO FUNCIONA: en un componente standalone todo lo que usa la plantilla va en imports.
  // Sin RouterLink los enlaces del menú quedan sin href y no navegan (no sale ningún error).
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly notificacion = inject(NotificacionService);
}
