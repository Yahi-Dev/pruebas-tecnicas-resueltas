// PARA USAR ESTE ARCHIVO
// Qué hace: tabla de rutas (URL → componente). El title de cada ruta se ve en la pestaña del navegador.
// Dónde va: src/app/
// VA CONECTADO CON: app.config.ts (provideRouter(routes)), el menú de app.html y los routerLink de cada pantalla.
import { Routes } from '@angular/router';

import { ProductoFormComponent } from './productos/producto-form.component';
import { ProductosListaComponent } from './productos/productos-lista.component';

export const routes: Routes = [
  { path: '', redirectTo: 'productos', pathMatch: 'full' },

  // CAMBIA AQUÍ: para otra entidad copia estas 3 líneas (clientes, clientes/nuevo, clientes/:id/editar),
  // cambia los componentes y agrega sus imports arriba. El :id lo lee producto-form.component.ts.
  { path: 'productos', component: ProductosListaComponent, title: 'Productos' },
  { path: 'productos/nuevo', component: ProductoFormComponent, title: 'Nuevo producto' },
  { path: 'productos/:id/editar', component: ProductoFormComponent, title: 'Editar producto' },

  // OJO: el comodín '**' va siempre al final. Una ruta escrita debajo nunca se usa (redirige a productos).
  { path: '**', redirectTo: 'productos' }
];
