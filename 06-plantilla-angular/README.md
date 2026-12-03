# 06 - Plantilla Angular (lista y formulario conectados a la API)

## Enunciado
> El equipo ya tiene la API de productos (`http://localhost:5010/api/productos`, proyecto 01) y necesita un frontend en Angular para administrarla:
> - Listado en una tabla con acciones Editar y Eliminar, y un botón para crear.
> - Formulario reactivo para crear y editar con validaciones: nombre obligatorio (máx. 100), descripción máx. 500, precio mayor que 0 y stock mayor o igual a 0.
> - Servicio con HttpClient y la URL base de la API en `environment`.
> - Interceptor que maneje los errores HTTP (API apagada, 400, 404, 409, 500) con mensajes claros.
> - Mostrar bajo cada campo los errores de validación que devuelve la API.
> - Estilo básico y limpio, sin librerías de UI.

## Copiar y pegar en 10 pasos
Pantalla para otra entidad (ejemplo: `clientes`) y cambio de API. Los comandos son de PowerShell, desde la carpeta del proyecto.

1. Copia esta carpeta completa sin `node_modules` (o crea el proyecto con los comandos de la sección Comandos y copia `src/app`, `src/environments` y `src/styles.css`). Corre `npm install`.
2. Apunta a tu API: cambia `apiUrl` en [environment.development.ts](src/environments/environment.development.ts) (lo usa `npm start`) y en [environment.ts](src/environments/environment.ts) (lo usa `npm run build`). En la API, CORS tiene que permitir `http://localhost:4200`.
3. Copia la carpeta de la entidad: `Copy-Item src/app/productos src/app/clientes -Recurse`
4. Renombra los archivos: `(Get-ChildItem src/app/clientes) | Rename-Item -NewName { $_.Name -replace 'producto', 'cliente' }`. Quedan `cliente.model.ts`, `cliente.service.ts`, `clientes-lista.component.*` y `cliente-form.component.*`.
5. En VS Code abre Reemplazar en archivos (Ctrl+Shift+H), pon `src/app/clientes` en "archivos para incluir", activa "Coincidir mayúsculas" (Alt+C) y reemplaza `Producto` → `Cliente` y luego `producto` → `cliente`. Así cambian clases, imports, selectores, `templateUrl`, la ruta `/clientes` y los textos (los plurales salen solos). Si la entidad es femenina, corrige a mano los textos ("Nueva cuenta", "Cuenta creada").
6. Modelo (`cliente.model.ts`, copia de [producto.model.ts](src/app/productos/producto.model.ts)): pon las propiedades del DTO de tu API en camelCase en `Cliente`, `CrearCliente` y `ActualizarCliente`.
7. Formulario (`cliente-form.component.ts` y `.html`, copia de [producto-form.component.ts](src/app/productos/producto-form.component.ts)): un control por propiedad con los mismos `Validators` que la API (PASO 1), el campo único del 409 (PASO 4) y, en el HTML, un bloque `.campo` por propiedad con un mensaje por validador.
8. Tabla (`clientes-lista.component.html`, copia de [productos-lista.component.html](src/app/productos/productos-lista.component.html)): cambia las columnas `<th>` y `<td>`.
9. Rutas y menú: en [app.routes.ts](src/app/app.routes.ts) agrega `clientes`, `clientes/nuevo` y `clientes/:id/editar` (antes de `'**'`) con sus imports; en [app.html](src/app/app.html) agrega `<a routerLink="/clientes" routerLinkActive="activo">Clientes</a>`.
10. Corre `npm start`, abre `http://localhost:4200/clientes` y prueba crear, editar y eliminar. Si no hay tiempo para los tests, borra los `.spec.ts` de la carpeta copiada; si los dejas, ajusta sus datos y corre `npx ng test --watch=false --browsers=ChromeHeadless`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [environment.development.ts](src/environments/environment.development.ts) | URL de la API para `npm start` | `apiUrl` |
| [environment.ts](src/environments/environment.ts) | URL de la API para `npm run build` | `apiUrl` de producción |
| [app.config.ts](src/app/app.config.ts) | Registra el router y `provideHttpClient(withInterceptors([errorInterceptor]))` | Nada; otro interceptor va en el mismo arreglo |
| [app.routes.ts](src/app/app.routes.ts) | Rutas `/productos`, `/productos/nuevo` y `/productos/:id/editar` | 3 rutas por entidad, siempre antes de `'**'` |
| [app.html](src/app/app.html) | Menú, mensaje de éxito o error y `<router-outlet>` | Un enlace por entidad |
| [core/error.interceptor.ts](src/app/core/error.interceptor.ts) | Traduce 0, 400, 404, 409 y 500 a mensajes claros y relanza el error | Los textos |
| [core/notificacion.service.ts](src/app/core/notificacion.service.ts) | Mensaje arriba de la pantalla (se cierra solo a los 5 s) | Nada |
| [productos/producto.model.ts](src/app/productos/producto.model.ts) | Interfaces iguales a los DTO de la API | Propiedades |
| [productos/producto.service.ts](src/app/productos/producto.service.ts) | Listar, obtener, crear, actualizar y eliminar con HttpClient | El recurso (`/productos`) |
| [productos/productos-lista.component.ts](src/app/productos/productos-lista.component.ts) (+ `.html`, `.css`) | Tabla con estados cargando, error y vacío; Eliminar con confirmación | Columnas del HTML |
| [productos/producto-form.component.ts](src/app/productos/producto-form.component.ts) (+ `.html`, `.css`) | Formulario reactivo de crear y editar; pinta bajo cada campo los errores 400 y 409 de la API | Controles, `Validators` y mensajes del HTML |
| [styles.css](src/styles.css) | Colores, botones y tarjeta de página para toda la app | Colores de `:root` |
| `*.spec.ts` | 12 tests (app, interceptor, servicio, lista y formulario) con `HttpTestingController`, sin API real | Datos de ejemplo y nombres |

## Qué ve el usuario con cada error de la API
| Status | Mensaje arriba (interceptor) | Qué más pasa |
|---|---|---|
| 0 | "No se pudo conectar con la API. Revisa que esté corriendo y que CORS permita http://localhost:4200." | La lista muestra "No se pudo cargar la lista" con el botón Reintentar |
| 400 con `errors` | "Hay datos inválidos. Revisa los campos marcados." | Cada `errors.Campo` sale bajo su campo; los que no coinciden con ningún campo, en una lista bajo el formulario |
| 404 | El `detail` de la API o "El registro no existe o ya fue eliminado." | Al editar vuelve a la lista; al eliminar recarga la lista |
| 409 | El `detail` de la API (nombre duplicado) | El mensaje sale también bajo Nombre |
| 500 | "Ocurrió un error en el servidor. Intenta de nuevo más tarde." | Nada más; el detalle técnico queda en el log de la API |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `Can't bind to 'formGroup' since it isn't a known property of 'form'` | Falta `ReactiveFormsModule` en `imports` del componente | `imports: [ReactiveFormsModule, RouterLink]` |
| `NullInjectorError: No provider for _HttpClient!` | Falta `provideHttpClient()` | Agrégalo en `app.config.ts` (en tests: `provideHttpClient(), provideHttpClientTesting()`) |
| `Access to XMLHttpRequest at 'http://localhost:5010/api/productos' from origin 'http://localhost:4200' has been blocked by CORS policy` | La API no permite el origen del front | En la API: `AddCors` con `WithOrigins("http://localhost:4200")` y `app.UseCors(...)` antes de `MapControllers()` |
| `GET http://localhost:5010/api/productos net::ERR_CONNECTION_REFUSED` | API apagada o `apiUrl` con otro puerto | Levanta la API y revisa `apiUrl` en environment.development.ts |
| `TS2307: Cannot find module './cliente.model' or its corresponding type declarations.` | Renombraste un archivo y el import no coincide (o al revés) | Igualar nombre de archivo e import (pasos 4 y 5) |
| `No pipe found with name 'currency'` | El pipe no está en `imports` del componente | `imports: [RouterLink, CurrencyPipe, DatePipe]` |
| La API responde 400 con `The JSON value could not be converted to System.Decimal` | Un `<input type="text">` manda el número como string | Usa `<input type="number">` |
| `npx : File C:\Program Files\nodejs\npx.ps1 cannot be loaded because running scripts is disabled on this system.` | PowerShell bloquea los scripts | Usa `npx.cmd ...` o `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` |
| `Port 4200 is already in use.` | Ya hay otro `ng serve` abierto | Ciérralo o usa `npx ng serve --port 4300` (y agrega ese origen al CORS de la API) |
| Entrar a `/clientes` te devuelve a `/productos` | Falta la ruta (el comodín `'**'` redirige) | Agrega las rutas en app.routes.ts antes de `'**'` |

## Cómo lo explico al evaluador
- Separé `core` (interceptor y notificaciones, se registran una sola vez) de una carpeta por entidad con modelo, servicio, lista y formulario; agregar otra pantalla es copiar la carpeta y registrar tres rutas.
- Centralicé los errores HTTP en un interceptor funcional: traduce 0, 400, 404, 409 y 500 a mensajes claros y relanza el error para que cada pantalla decida qué más hacer.
- El formulario reactivo repite las reglas de la API para responder al instante, pero la API sigue mandando: si responde 400 o 409, pinto su mensaje bajo el campo que corresponde.
- La URL de la API vive en environments, así cambio entre local y producción sin tocar código; el estado de cada pantalla (cargando, error, guardando) lo llevo con signals.

## Comandos
```bash
# Desde la carpeta 06-plantilla-angular. Antes, levanta la API del proyecto 01 (http://localhost:5010).
npm install
npm start                                            # ng serve en http://localhost:4200 (usa environment.development.ts)
npm run build                                        # compila a dist/banco-web (usa environment.ts)
npx ng test --watch=false --browsers=ChromeHeadless  # 12 tests con Karma y Chrome sin ventana

# Crear un proyecto igual desde cero (Angular CLI 20; si pregunta algo más, Enter deja la opción por defecto)
npx -y @angular/cli@20 new banco-web --skip-git --style=css --ssr=false --routing --zoneless=false
cd banco-web
npx ng generate environments
```
