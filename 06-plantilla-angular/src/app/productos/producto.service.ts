// PARA USAR ESTE ARCHIVO
// Qué hace: llama a la API de productos con HttpClient (listar, obtener, crear, actualizar, eliminar).
// Dónde va: src/app/productos/
// Depende de: HttpClient (provideHttpClient en app.config.ts) y environment.apiUrl.
// Registrar: no hace falta, providedIn: 'root' lo deja disponible en toda la app.
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../environments/environment';
import { ActualizarProducto, CrearProducto, Producto } from './producto.model';

@Injectable({ providedIn: 'root' })
export class ProductoService {
  private readonly http = inject(HttpClient);

  // CAMBIA AQUÍ: nombre del recurso en la API (/productos → /clientes).
  // VA CONECTADO CON: src/environments/environment*.ts (apiUrl = http://localhost:5010/api).
  private readonly url = `${environment.apiUrl}/productos`;

  // OJO: las llamadas no salen hasta que alguien hace subscribe() (o usa el pipe async en el HTML).
  listar(): Observable<Producto[]> {
    return this.http.get<Producto[]>(this.url);
  }

  obtener(id: number): Observable<Producto> {
    return this.http.get<Producto>(`${this.url}/${id}`);
  }

  // 201 con el producto creado. 400 (validación) y 409 (nombre duplicado) los maneja el formulario.
  crear(producto: CrearProducto): Observable<Producto> {
    return this.http.post<Producto>(this.url, producto);
  }

  // OJO: PUT y DELETE responden 204 sin cuerpo, por eso devuelven Observable<void>.
  actualizar(id: number, producto: ActualizarProducto): Observable<void> {
    return this.http.put<void>(`${this.url}/${id}`, producto);
  }

  eliminar(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
}
