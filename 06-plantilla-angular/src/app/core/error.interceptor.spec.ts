// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el interceptor sin API real: HttpTestingController responde con el status que le digas.
// Correr: npx ng test --watch=false --browsers=ChromeHeadless
import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { errorInterceptor } from './error.interceptor';
import { NotificacionService } from './notificacion.service';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let notificacion: NotificacionService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      // OJO: el interceptor se registra igual que en app.config.ts; provideHttpClientTesting() va después.
      providers: [provideHttpClient(withInterceptors([errorInterceptor])), provideHttpClientTesting()]
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    notificacion = TestBed.inject(NotificacionService);
  });

  afterEach(() => httpTesting.verify());

  it('status0_ApiApagada_MuestraMensajeYRelanzaElError', () => {
    // Arrange
    let statusRecibido = -1;
    http.get('/api/productos').subscribe({
      error: (error: HttpErrorResponse) => (statusRecibido = error.status)
    });

    // Act: status 0 es lo que llega cuando la API está apagada o CORS bloquea la respuesta.
    httpTesting.expectOne('/api/productos').error(new ProgressEvent('error'), { status: 0 });

    // Assert
    expect(statusRecibido).toBe(0);
    expect(notificacion.mensaje()?.tipo).toBe('error');
    expect(notificacion.mensaje()?.texto).toContain('No se pudo conectar con la API');
  });

  it('status409_ConDetail_MuestraElDetailDeLaApi', () => {
    // Arrange
    http.post('/api/productos', {}).subscribe({ error: () => undefined });

    // Act
    httpTesting.expectOne('/api/productos').flush(
      { title: 'Conflict', status: 409, detail: 'Ya existe un producto con el nombre Chequera.' },
      { status: 409, statusText: 'Conflict' }
    );

    // Assert
    expect(notificacion.mensaje()).toEqual({
      tipo: 'error',
      texto: 'Ya existe un producto con el nombre Chequera.'
    });
  });
});
