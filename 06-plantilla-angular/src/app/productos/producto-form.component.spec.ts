// PARA USAR ESTE ARCHIVO
// Qué hace: prueba las validaciones del formulario y que los errores 400 de la API salgan bajo el campo.
// Correr: npx ng test --watch=false --browsers=ChromeHeadless
// CAMBIA AQUÍ: al copiar a otra entidad, cambia el componente, los campos de setValue y la ruta (/productos).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { environment } from '../../environments/environment';
import { ProductoFormComponent } from './producto-form.component';

describe('ProductoFormComponent', () => {
  let fixture: ComponentFixture<ProductoFormComponent>;
  let component: ProductoFormComponent;
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductoFormComponent],
      // provideRouter([]) deja la ruta sin :id, así que el formulario arranca en modo crear.
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductoFormComponent);
    component = fixture.componentInstance;
    httpTesting = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  // También confirma que no salió ninguna petición que el test no esperaba.
  afterEach(() => httpTesting.verify());

  it('guardar_FormularioVacio_NoLlamaALaApiYMarcaErrores', () => {
    // Act
    component.guardar();
    fixture.detectChanges();

    // Assert
    expect(component.form.invalid).toBeTrue();
    expect(component.tieneError('nombre', 'required')).toBeTrue();
    expect(component.tieneError('precio', 'required')).toBeTrue();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('El nombre es obligatorio.');
  });

  it('precio_Cero_EsInvalidoPorqueLaApiExigeMayorQueCero', () => {
    // Act
    component.form.controls.precio.setValue(0);

    // Assert
    expect(component.form.controls.precio.hasError('mayorQueCero')).toBeTrue();
  });

  it('guardar_ApiDevuelve400_PintaElErrorBajoElCampo', () => {
    // Arrange: "   " pasa el required del cliente, pero se envía recortado ("") y la API lo rechaza.
    component.form.setValue({ nombre: '   ', descripcion: '', precio: 150, stock: 3, activo: true });

    // Act
    component.guardar();
    const peticion = httpTesting.expectOne(`${environment.apiUrl}/productos`);
    peticion.flush(
      {
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: { Nombre: ['El nombre no puede estar vacío.'] }
      },
      { status: 400, statusText: 'Bad Request' }
    );
    fixture.detectChanges();

    // Assert
    expect(peticion.request.method).toBe('POST');
    expect(peticion.request.body.nombre).toBe('');
    expect(component.errorDeLaApi('nombre')).toBe('El nombre no puede estar vacío.');
    expect(component.guardando()).toBeFalse();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('El nombre no puede estar vacío.');
  });
});
