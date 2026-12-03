// PARA USAR ESTE ARCHIVO
// Qué hace: guarda el mensaje que se ve arriba de cada pantalla (éxito en verde, error en rojo) y lo borra a los 5 s.
// Dónde va: src/app/core/
// Depende de: nada. Lo llaman error.interceptor.ts (errores HTTP) y los componentes (mensajes de éxito).
// Registrar: no hace falta, providedIn: 'root' crea una sola instancia para toda la app.
import { Injectable, signal } from '@angular/core';

export interface Notificacion {
  tipo: 'exito' | 'error';
  texto: string;
}

@Injectable({ providedIn: 'root' })
export class NotificacionService {
  // VA CONECTADO CON: app.html, que pinta mensaje() encima del <router-outlet>.
  readonly mensaje = signal<Notificacion | null>(null);
  private temporizador?: ReturnType<typeof setTimeout>;

  exito(texto: string): void {
    this.mostrar({ tipo: 'exito', texto });
  }

  error(texto: string): void {
    this.mostrar({ tipo: 'error', texto });
  }

  cerrar(): void {
    this.mensaje.set(null);
  }

  private mostrar(notificacion: Notificacion): void {
    this.mensaje.set(notificacion);
    // OJO: cancelar el temporizador anterior; si no, un mensaje viejo borra antes de tiempo el nuevo.
    clearTimeout(this.temporizador);
    this.temporizador = setTimeout(() => this.cerrar(), 5000);
  }
}
