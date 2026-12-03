// PARA USAR ESTE ARCHIVO
// Qué hace: pantalla /productos. Carga la lista desde la API, la pinta en una tabla y permite eliminar.
// Dónde va: src/app/productos/
// Depende de: ProductoService y NotificacionService.
// Registrar: ruta 'productos' en app.routes.ts.
import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { NotificacionService } from '../core/notificacion.service';
import { Producto } from './producto.model';
import { ProductoService } from './producto.service';

@Component({
  // CAMBIA AQUÍ: selector, templateUrl y styleUrl al copiar (app-clientes-lista, ./clientes-lista.component.html...).
  selector: 'app-productos-lista',
  // SIN ESTO NO FUNCIONA: los pipes y RouterLink que usa el HTML. Si falta un pipe sale
  // "No pipe found with name 'currency'"; si falta RouterLink, "Can't bind to 'routerLink'".
  imports: [RouterLink, CurrencyPipe, DatePipe],
  templateUrl: './productos-lista.component.html',
  styleUrl: './productos-lista.component.css'
})
export class ProductosListaComponent implements OnInit {
  private readonly productoService = inject(ProductoService);
  private readonly notificacion = inject(NotificacionService);

  // Estado de la pantalla con signals: el HTML los lee como productos(), cargando(), error().
  readonly productos = signal<Producto[]>([]);
  readonly cargando = signal(true);
  readonly error = signal(false);

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set(false);
    // OJO: HttpClient emite una vez y completa, así que este subscribe no necesita unsubscribe.
    // Con observables que no terminan (interval, valueChanges, eventos del router) usa takeUntilDestroyed() o el pipe async.
    this.productoService.listar().subscribe({
      next: (productos) => {
        this.productos.set(productos);
        this.cargando.set(false);
      },
      error: () => {
        // El mensaje ya lo mostró error.interceptor.ts; aquí solo se cambia el estado de la pantalla.
        this.error.set(true);
        this.cargando.set(false);
      }
    });
  }

  eliminar(producto: Producto): void {
    if (!confirm(`¿Eliminar el producto "${producto.nombre}"?`)) {
      return;
    }
    this.productoService.eliminar(producto.id).subscribe({
      next: () => {
        this.notificacion.exito('Producto eliminado.');
        this.cargar();
      },
      // 404 si otra persona ya lo borró: el interceptor avisa y se recarga la lista para verla al día.
      error: () => this.cargar()
    });
  }
}
