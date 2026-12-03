// PARA USAR ESTE ARCHIVO
// Qué hace: tipos que reflejan los DTO de la API (mismos nombres de propiedad, en camelCase como los manda .NET).
// Dónde va: src/app/productos/
// CAMBIA AQUÍ: al copiar a otra entidad, renombra Producto y pon las propiedades de tu DTO.

// Respuesta de GET /api/productos y GET /api/productos/{id}.
export interface Producto {
  id: number;
  nombre: string;
  descripcion: string | null;
  precio: number;
  stock: number;
  activo: boolean;
  // OJO: la fecha llega como texto ISO; en el HTML se formatea con el pipe date.
  fechaCreacion: string;
}

// Cuerpo de POST /api/productos.
export interface CrearProducto {
  nombre: string;
  descripcion: string | null;
  precio: number;
  stock: number;
}

// Cuerpo de PUT /api/productos/{id}: lo mismo que crear, más activo.
export interface ActualizarProducto extends CrearProducto {
  activo: boolean;
}
