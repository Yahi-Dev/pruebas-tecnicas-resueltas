// PARA USAR ESTE ARCHIVO
// Qué hace: atrapa los errores HTTP de TODAS las llamadas, muestra un mensaje claro y relanza el error.
// Dónde va: src/app/core/
// Depende de: NotificacionService.
// Registrar: provideHttpClient(withInterceptors([errorInterceptor])) en app.config.ts.
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { NotificacionService } from './notificacion.service';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  // OJO: inject() solo funciona aquí arriba. Dentro de catchError sale NG0203 (inject() fuera de contexto).
  const notificacion = inject(NotificacionService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      notificacion.error(traducirError(error));
      // OJO: relanzar el error para que el componente también se entere
      // (pinta los errores bajo cada campo, quita el "Guardando...", vuelve a la lista).
      return throwError(() => error);
    })
  );
};

// La API responde ProblemDetails: { title, status, detail } y en 400 además { errors: { "Campo": ["..."] } }.
// CAMBIA AQUÍ: los textos que ve el usuario.
function traducirError(error: HttpErrorResponse): string {
  const detalle: string | undefined = error.error?.detail;

  switch (error.status) {
    case 0:
      // OJO: status 0 = la petición no llegó a la API: está apagada, el puerto de apiUrl está mal o CORS la bloqueó.
      // En la consola del navegador (F12) sale ERR_CONNECTION_REFUSED o "blocked by CORS policy".
      return 'No se pudo conectar con la API. Revisa que esté corriendo y que CORS permita http://localhost:4200.';
    case 400:
      return error.error?.errors
        ? 'Hay datos inválidos. Revisa los campos marcados.'
        : (detalle ?? 'La solicitud no es válida.');
    case 404:
      return detalle ?? 'El registro no existe o ya fue eliminado.';
    case 409:
      return detalle ?? 'Ya existe un registro con esos datos.';
    case 500:
      // El detalle técnico se queda en el log de la API; al usuario solo un mensaje general.
      return 'Ocurrió un error en el servidor. Intenta de nuevo más tarde.';
    default:
      return detalle ?? `Error inesperado (${error.status}).`;
  }
}
