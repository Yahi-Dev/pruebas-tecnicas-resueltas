// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el servicio sin API real. HttpTestingController atrapa cada petición y responde lo que le digas.
// Correr: npx ng test --watch=false --browsers=ChromeHeadless
// CAMBIA AQUÍ: al copiar a otra entidad, cambia Producto, los datos de ejemplo y la ruta (/productos).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../environments/environment';
import { CrearProducto, Producto } from './producto.model';
import { ProductoService } from './producto.service';

describe('ProductoService', () => {
  const url = `${environment.apiUrl}/productos`;
  let service: ProductoService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      // OJO: primero provideHttpClient() y después provideHttpClientTesting().
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(ProductoService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  // Falla si quedó una petición sin responder o salió una que el test no esperaba.
  afterEach(() => httpTesting.verify());

  it('listar_ApiDevuelveProductos_HaceGetYDevuelveLaLista', () => {
    // Arrange
    const productos: Producto[] = [
      {
        id: 1,
        nombre: 'Chequera',
        descripcion: null,
        precio: 250,
        stock: 10,
        activo: true,
        fechaCreacion: '2026-01-15T10:00:00Z'
      }
    ];
    let resultado: Producto[] = [];

    // Act
    service.listar().subscribe((respuesta) => (resultado = respuesta));
    const peticion = httpTesting.expectOne(url);
    peticion.flush(productos);

    // Assert
    expect(peticion.request.method).toBe('GET');
    expect(resultado).toEqual(productos);
  });

  it('crear_DatosValidos_HacePostConElCuerpo', () => {
    // Arrange
    const nuevo: CrearProducto = { nombre: 'Tarjeta de débito', descripcion: null, precio: 100, stock: 5 };

    // Act
    service.crear(nuevo).subscribe();
    const peticion = httpTesting.expectOne(url);
    peticion.flush(
      { id: 2, ...nuevo, activo: true, fechaCreacion: '2026-01-15T10:00:00Z' },
      { status: 201, statusText: 'Created' }
    );

    // Assert
    expect(peticion.request.method).toBe('POST');
    expect(peticion.request.body).toEqual(nuevo);
  });

  it('eliminar_ConId_HaceDeleteALaUrlDelProducto', () => {
    // Act
    service.eliminar(7).subscribe();
    const peticion = httpTesting.expectOne(`${url}/7`);
    peticion.flush(null, { status: 204, statusText: 'No Content' });

    // Assert
    expect(peticion.request.method).toBe('DELETE');
  });
});
