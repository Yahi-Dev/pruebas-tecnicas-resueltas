// PARA USAR ESTE ARCHIVO
// Qué hace: pantalla para crear (/productos/nuevo) y editar (/productos/:id/editar) con formulario reactivo.
// Dónde va: src/app/productos/
// Depende de: ProductoService, NotificacionService y ReactiveFormsModule.
// Registrar: rutas 'productos/nuevo' y 'productos/:id/editar' en app.routes.ts.
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';

import { NotificacionService } from '../core/notificacion.service';
import { CrearProducto } from './producto.model';
import { ProductoService } from './producto.service';

// Validador propio: Validators.min(0) dejaría pasar el 0 y la API exige precio > 0.
function mayorQueCero(control: AbstractControl): ValidationErrors | null {
  const valor = control.value;
  return valor === null || valor > 0 ? null : { mayorQueCero: true };
}

@Component({
  // CAMBIA AQUÍ: selector, templateUrl y styleUrl al copiar (app-cliente-form, ./cliente-form.component.html...).
  selector: 'app-producto-form',
  // SIN ESTO NO FUNCIONA: ReactiveFormsModule en imports. Si falta, sale
  // "Can't bind to 'formGroup' since it isn't a known property of 'form'".
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './producto-form.component.html',
  styleUrl: './producto-form.component.css'
})
export class ProductoFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly productoService = inject(ProductoService);
  private readonly notificacion = inject(NotificacionService);

  // null = crear; con número = editar. Sale del :id de la ruta 'productos/:id/editar'.
  readonly id = Number(this.route.snapshot.paramMap.get('id')) || null;
  readonly guardando = signal(false);
  // Errores de la API que no corresponden a ningún campo del formulario.
  readonly erroresGenerales = signal<string[]>([]);

  // PASO 1: el formulario con las mismas reglas que valida la API.
  // CAMBIA AQUÍ: un control por cada propiedad de tu entidad, con sus Validators.
  readonly form = this.fb.nonNullable.group({
    nombre: ['', [Validators.required, Validators.maxLength(100)]],
    descripcion: ['', [Validators.maxLength(500)]],
    precio: [null as number | null, [Validators.required, mayorQueCero]],
    // pattern: solo enteros (el negativo ya lo atrapa min).
    stock: [0 as number | null, [Validators.required, Validators.min(0), Validators.pattern(/^-?\d+$/)]],
    activo: [true]
  });

  // PASO 2: si es edición, traer el producto y cargarlo en el formulario.
  ngOnInit(): void {
    if (this.id === null) {
      return;
    }
    this.productoService.obtener(this.id).subscribe({
      // OJO: patchValue ignora lo que no es control (id, fechaCreacion). descripcion puede venir null.
      next: (producto) => this.form.patchValue({ ...producto, descripcion: producto.descripcion ?? '' }),
      // 404: el interceptor ya mostró el mensaje; se vuelve a la lista.
      error: () => this.router.navigate(['/productos'])
    });
  }

  // PASO 3: validar en el cliente y llamar a la API (POST si es nuevo, PUT si es edición).
  guardar(): void {
    if (this.form.invalid) {
      // Marca todo como tocado para que salgan los mensajes de los campos que el usuario no tocó.
      this.form.markAllAsTouched();
      return;
    }

    const valores = this.form.getRawValue();
    const datos: CrearProducto = {
      nombre: valores.nombre.trim(),
      descripcion: valores.descripcion.trim() || null,
      // OJO: con <input type="number"> Angular ya entrega number; Number() cubre el caso de un input type="text".
      precio: Number(valores.precio),
      stock: Number(valores.stock)
    };

    const peticion: Observable<unknown> =
      this.id === null
        ? this.productoService.crear(datos)
        : this.productoService.actualizar(this.id, { ...datos, activo: valores.activo });

    this.guardando.set(true);
    this.erroresGenerales.set([]);
    peticion.subscribe({
      next: () => {
        this.notificacion.exito(this.id === null ? 'Producto creado.' : 'Producto actualizado.');
        this.router.navigate(['/productos']);
      },
      error: (error: HttpErrorResponse) => {
        this.guardando.set(false);
        this.mostrarErroresDeLaApi(error);
      }
    });
  }

  // Lo usa el HTML: true si el campo ya se tocó y tiene ese error ('required', 'maxlength', 'min'...).
  tieneError(campo: string, error: string): boolean {
    const control = this.form.get(campo);
    return !!control && control.touched && control.hasError(error);
  }

  // Lo usa el HTML: el mensaje que mandó la API para ese campo, o null.
  errorDeLaApi(campo: string): string | null {
    return this.form.get(campo)?.getError('api') ?? null;
  }

  // PASO 4: llevar los errores de la API al formulario para verlos bajo cada campo.
  // 400 → { errors: { "Nombre": ["..."] } }. 409 → nombre duplicado (ProblemDetails con detail).
  private mostrarErroresDeLaApi(error: HttpErrorResponse): void {
    if (error.status === 400 && error.error?.errors) {
      const generales: string[] = [];
      for (const [clave, mensajes] of Object.entries(error.error.errors as Record<string, string[]>)) {
        // OJO: la API manda "Nombre" (PascalCase) y el control se llama "nombre" (camelCase).
        const control = this.form.get(clave.charAt(0).toLowerCase() + clave.slice(1));
        if (control) {
          control.setErrors({ api: mensajes.join(' ') });
          control.markAsTouched();
        } else {
          generales.push(...mensajes);
        }
      }
      this.erroresGenerales.set(generales);
    }

    if (error.status === 409) {
      // CAMBIA AQUÍ: el campo que tu API exige único.
      this.form.controls.nombre.setErrors({ api: error.error?.detail ?? 'Ya existe un producto con ese nombre.' });
      this.form.controls.nombre.markAsTouched();
    }
  }
}
