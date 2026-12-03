// PARA USAR ESTE ARCHIVO
// Qué hace: providers globales de la app (detección de cambios, rutas y HttpClient con el interceptor de errores).
// Dónde va: src/app/ (lo usa main.ts en bootstrapApplication(App, appConfig)).
// Depende de: app.routes.ts y core/error.interceptor.ts.
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZoneChangeDetection
} from '@angular/core';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { errorInterceptor } from './core/error.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZoneChangeDetection({ eventCoalescing: true }),
    // VA CONECTADO CON: app.routes.ts (la lista de rutas).
    provideRouter(routes),
    // SIN ESTO NO FUNCIONA: provideHttpClient. Si falta, sale "NullInjectorError: No provider for _HttpClient!".
    // withInterceptors registra core/error.interceptor.ts; sin él los errores de la API no muestran mensaje.
    provideHttpClient(withInterceptors([errorInterceptor]))
  ]
};
