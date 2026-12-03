// PARA USAR ESTE ARCHIVO
// Qué hace: prueba que la app arranca y que el menú tiene el enlace a Productos.
// Correr: npx ng test --watch=false --browsers=ChromeHeadless
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      // SIN ESTO NO FUNCIONA: el menú usa routerLink, que necesita el Router. Sin provideRouter sale un NullInjectorError.
      providers: [provideRouter([])]
    }).compileComponents();
  });

  it('crear_SinParametros_CreaLaApp', () => {
    // Act
    const fixture = TestBed.createComponent(App);

    // Assert
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('render_Menu_MuestraEnlaceAProductos', () => {
    // Arrange
    const fixture = TestBed.createComponent(App);

    // Act
    fixture.detectChanges();

    // Assert
    const enlace = (fixture.nativeElement as HTMLElement).querySelector('nav a');
    expect(enlace?.textContent).toContain('Productos');
    expect(enlace?.getAttribute('href')).toBe('/productos');
  });
});
