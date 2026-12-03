// PARA USAR ESTE ARCHIVO
// Qué hace: prueba que la tabla pinte lo que devuelve la API y que muestre el estado de error si la API no responde.
// Correr: npx ng test --watch=false --browsers=ChromeHeadless
// CAMBIA AQUÍ: al copiar a otra entidad, cambia el componente, los datos de ejemplo y la ruta (/productos).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { environment } from '../../environments/environment';
import { ProductosListaComponent } from './productos-lista.component';

describe('ProductosListaComponent', () => {
  const url = `${environment.apiUrl}/productos`;
  let fixture: ComponentFixture<ProductosListaComponent>;
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductosListaComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductosListaComponent);
    httpTesting = TestBed.inject(HttpTestingController);
    // OJO: el primer detectChanges() ejecuta ngOnInit, que es el que hace el GET.
    fixture.detectChanges();
  });

  afterEach(() => httpTesting.verify());

  it('cargar_ApiDevuelveProductos_PintaUnaFilaPorProducto', () => {
    // Act
    httpTesting.expectOne(url).flush([
      {
        id: 1,
        nombre: 'Chequera',
        descripcion: '50 cheques',
        precio: 250,
        stock: 10,
        activo: true,
        fechaCreacion: '2026-01-15T10:00:00Z'
      },
      {
        id: 2,
        nombre: 'Token de seguridad',
        descripcion: null,
        precio: 1500.5,
        stock: 0,
        activo: false,
        fechaCreacion: '2026-02-01T08:30:00Z'
      }
    ]);
    fixture.detectChanges();

    // Assert
    const filas = (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr');
    expect(filas.length).toBe(2);
    expect(filas[0].textContent).toContain('Chequera');
    expect(filas[0].textContent).toContain('RD$250.00');
    expect(filas[1].textContent).toContain('RD$1,500.50');
    expect(filas[1].textContent).toContain('Inactivo');
  });

  it('cargar_ApiApagada_MuestraErrorYBotonReintentar', () => {
    // Act: status 0 = la API no respondió.
    httpTesting.expectOne(url).error(new ProgressEvent('error'), { status: 0 });
    fixture.detectChanges();

    // Assert
    const texto = (fixture.nativeElement as HTMLElement).textContent;
    expect(texto).toContain('No se pudo cargar la lista.');
    expect(texto).toContain('Reintentar');
  });
});
