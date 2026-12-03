# 30 - React consumiendo una API (CRUD de cuentas con hooks y fetch)

## Enunciado
> El banco ya tiene la API de cuentas (proyecto 09, `http://localhost:5090/api/v1/cuentas`) y pide un front en React con TypeScript:
> - Listado paginado con filtros (titular, tipo, activa) y estados de carga, error y sin resultados.
> - Crear y editar con validación en el navegador; los errores de la API (400 por campo, 409 número repetido) se muestran bajo su campo.
> - Eliminar con confirmación.
> - Las llamadas con `fetch` en un módulo aparte, con la URL base en una variable de entorno, y un hook propio con `useState` y `useEffect` que cancele la petición anterior.
> - Sin librerías de UI ni de estado (CSS simple). Tests de la lista con `fetch` simulado, de un mensaje de error y de la validación del formulario.

Vite + React 19 + TypeScript (plantilla `react-ts` con ESLint), puerto 5173. Consume la API 09 tal cual: su CORS ya permite `http://localhost:5173`. 29 tests con Vitest y Testing Library.

## Copiar y pegar en 7 pasos
1. Crea el proyecto: `npm create vite@latest banco-react -- --template react-ts --eslint --no-immediate`, luego `cd banco-react` y `npm install`. Borra `src/assets`, `src/App.css` y `public/icons.svg` (son de la página de ejemplo).
2. Paquetes de tests: `npm install -D vitest jsdom @testing-library/react @testing-library/dom @testing-library/user-event @testing-library/jest-dom`. Copia [vite.config.ts](vite.config.ts) (puerto fijo y sección `test`), la carpeta [src/test](src/test) y agrega `"test": "vitest run"` en `scripts` de `package.json`.
3. Copia [src/api/cuentas.ts](src/api/cuentas.ts), [src/vite-env.d.ts](src/vite-env.d.ts) y [.env.example](.env.example). Para otra entidad cambia `RECURSO`, las interfaces (iguales a los DTO de tu API, en camelCase) y las 5 funciones.
4. Copia [src/hooks/useCuentas.ts](src/hooks/useCuentas.ts); si tu filtro tiene otros campos, cámbialos en el destructuring, en `clave` y en el arreglo de dependencias.
5. Copia [src/components](src/components) (lista y formulario), [src/App.tsx](src/App.tsx) y [src/index.css](src/index.css). En la lista cambia las columnas; en el formulario, los campos, `validar` (mismas reglas y mensajes que la API) y `CAMPOS`.
6. En la API, CORS tiene que permitir `http://localhost:5173` (la 09 ya lo hace). Si no puedes tocar la API, usa el proxy de Vite (más abajo).
7. Levanta la API, corre `npm run dev` y abre `http://localhost:5173`. Antes de entregar: `npm run build`, `npm run lint` y `npm test`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [.env.example](.env.example) | `VITE_API_URL`, la URL de la API. Se copia como `.env` (el `.env` no se sube). | La URL. |
| [vite.config.ts](vite.config.ts) | Puerto 5173 fijo (`strictPort`), el proxy comentado y la configuración de Vitest (jsdom + setup). | Puerto o proxy. |
| [src/api/cuentas.ts](src/api/cuentas.ts) | Tipos iguales a los DTO, `listarCuentas`, `obtenerCuenta`, `crearCuenta`, `actualizarCuenta`, `eliminarCuenta` con fetch, y `ApiError` (status, mensaje, errores por campo, ProblemDetails). | `RECURSO`, tipos y mensajes de `mensajePara`. |
| [src/hooks/useCuentas.ts](src/hooks/useCuentas.ts) | `useState` + `useEffect` con dependencias primitivas, cancelación con `AbortController` en el cleanup, `cargando`, `error` y `recargar`. | Los campos del filtro. |
| [src/components/ListaCuentas.tsx](src/components/ListaCuentas.tsx) | Filtros (se aplican con Buscar), tabla, paginación, Editar y Eliminar con `window.confirm`; estados cargando, error con Reintentar y sin resultados. | Columnas y filtros. |
| [src/components/FormularioCuenta.tsx](src/components/FormularioCuenta.tsx) | Crear (sin `cuenta`) o editar (con `cuenta`); valida como la API y pinta los 400 y el 409 bajo su campo. | Campos, `validar` y `CAMPOS`. |
| [src/App.tsx](src/App.tsx) | Lista o formulario, avisos de éxito o error, y el filtro guardado para que no se pierda al volver. | `FILTRO_INICIAL` (tamaño de página). |
| [src/main.tsx](src/main.tsx) | Monta la app dentro de `StrictMode`. | Nada. |
| [src/index.css](src/index.css) | Estilos de toda la app, sin librerías. | Colores de `:root`. |
| [src/test/](src/test) | `setup.ts` (matchers de jest-dom y limpieza entre tests) y `respuestas.ts` (cuentas y respuestas HTTP de ejemplo). | Datos de ejemplo. |
| `src/**/*.test.ts(x)` | 29 tests: módulo de API (10), hook (5), lista (7) y formulario (7), todos con `fetch` simulado. | Tus casos. |

### Qué ve el usuario con cada respuesta de la API
Los mensajes de 400, 404, 409 y 429 son los que devolvió la API 09 real.

| Respuesta | Dónde se ve | Mensaje |
|---|---|---|
| Sin respuesta (API apagada, otro puerto o CORS) | En la lista, con botón Reintentar; en el formulario, arriba | `No se pudo conectar con la API (http://localhost:5090). Revisa que esté corriendo y que CORS permita este origen.` |
| 400 con `errors` | Cada mensaje bajo su campo; las claves que no son campos (por ejemplo `dto`), arriba | `Hay datos inválidos. Revisa los campos marcados.` |
| 404 | Aviso arriba (editar o eliminar una cuenta que otra persona ya borró) | El `detail` de la API: `No existe una cuenta con id 13.` |
| 409 | Bajo Número de cuenta | `Ya existe una cuenta con el número 2000000001.` |
| 429 | En la lista o en el aviso | `Demasiadas peticiones. Espera 10 s y vuelve a intentar.` (lee `Retry-After`) |
| 500 | En la lista o en el aviso | `Ocurrió un error en el servidor. Intenta de nuevo más tarde (traceId ...).` |

### useEffect: arreglo de dependencias, cleanup y StrictMode
- Sin arreglo de dependencias el efecto corre después de cada render. Como guarda la respuesta en el estado y eso provoca otro render, pide la API sin parar (con la 09, a los pocos segundos llega el 429).
- Con `[]` corre una sola vez: al cambiar de página o de filtro no vuelve a pedir.
- `useCuentas` usa `[clave, pagina, tamanoPagina, titular, tipo, activa]`: corre al montar y cada vez que cambia un valor. Son valores primitivos a propósito: React compara cada dependencia con `Object.is`, y un objeto `filtro` creado en el render del padre es "distinto" en cada render, así que provocaría el mismo bucle.
- El cleanup (`return () => controlador.abort()`) corre antes del siguiente efecto y al desmontar. Cancela la petición vieja: sin él, si la página 2 responde después que la 3, la tabla mostraría la 2 aunque el usuario esté en la 3.
- `StrictMode` (en [main.tsx](src/main.tsx)) en desarrollo monta, desmonta y vuelve a montar cada componente para descubrir efectos sin cleanup. Por eso al abrir la página se ven dos GET en la pestaña Red, el primero cancelado (en el log de la API sale `HTTP GET /api/v1/cuentas responded 499`). En la versión de producción corre una sola vez; no hay que quitar `StrictMode`.
- La regla `react-hooks/set-state-in-effect` (ESLint de la plantilla) no deja hacer `setCargando(true)` al empezar el efecto. Por eso el hook no guarda `cargando`: lo calcula comparando la clave de la petición actual con la de la última respuesta, y solo llama a `setRespuesta` cuando llega la respuesta.

### Alternativa con axios
Con axios 1.22.0 (`npm install axios@1.22.0`) el módulo queda así (probado que compila con este `tsconfig`):
```ts
import axios, { type AxiosError } from 'axios';
import { ApiError } from './cuentas';
import type { CrearCuenta, Cuenta, FiltroCuentas, PaginaResultado, ProblemDetails } from './cuentas';

const http = axios.create({ baseURL: `${import.meta.env.VITE_API_URL ?? 'http://localhost:5090'}/api/v1` });

// axios lanza en cualquier status fuera de 2xx; el ProblemDetails viene en error.response.data.
http.interceptors.response.use(undefined, (error: AxiosError<ProblemDetails>) => {
  if (axios.isCancel(error)) return Promise.reject(error); // cancelada con AbortController
  const problema = error.response?.data;
  return Promise.reject(new ApiError(error.response?.status ?? 0, problema?.detail ?? problema?.title ?? error.message, problema));
});

export const listarCuentas = (filtro: FiltroCuentas, signal?: AbortSignal) =>
  http.get<PaginaResultado<Cuenta>>('/cuentas', { params: filtro, signal }).then((r) => r.data);
export const crearCuenta = (datos: CrearCuenta) => http.post<Cuenta>('/cuentas', datos).then((r) => r.data);
export const eliminarCuenta = (id: number) => http.delete(`/cuentas/${id}`); // 204: r.data queda vacío, sin error
```
Diferencias con fetch: axios lanza solo en 4xx y 5xx (fetch no: hay que revisar `respuesta.ok`), convierte el JSON, arma el query string con `params` (la 09 ignora `tipo=` y `titular=` vacíos) y centraliza los errores en un interceptor. Con fetch no hay que instalar nada; por eso aquí va fetch.

### Alternativa a CORS: el proxy de Vite
Si la API no tiene CORS para el front (y no se puede tocar), Vite puede reenviar las peticiones:
```ts
// vite.config.ts
server: { port: 5173, strictPort: true, proxy: { '/api': 'http://localhost:5090' } },
```
```bash
# .env (vacía a propósito: las URL quedan relativas, /api/v1/cuentas)
VITE_API_URL=
```
El navegador llama a `http://localhost:5173/api/v1/cuentas` (su mismo origen, así que no hay CORS) y el servidor de Vite reenvía a la 5090. Probado desde un origen que la 09 no permite: la tabla carga sin errores de CORS. OJO: el proxy solo existe en `npm run dev`; en producción lo hace el servidor web (IIS, nginx) o la API habilita CORS.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| Consola del navegador: `Access to fetch at 'http://localhost:5090/api/v1/cuentas?pagina=1&tamanoPagina=5' from origin 'http://localhost:5174' has been blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present on the requested resource.` | El front corre en un origen que no está en `Cors:OrigenesPermitidos` de la API. | Abrir `http://localhost:5173` (el puerto fijo), agregar el origen en el `appsettings.json` de la API o usar el proxy de Vite. |
| En pantalla `No se pudo conectar con la API (http://localhost:5090)...` y en consola `net::ERR_CONNECTION_REFUSED` | La API está apagada o en otro puerto. | `cd 09-api-nivel-produccion` y `dotnet run --project src/Cuentas.Api`; revisar `VITE_API_URL`. |
| `error when starting dev server: Error: Port 5173 is already in use` o `Error: Found another Vite dev process for this project at http://localhost:5173/` | Otra app usa el 5173, o este mismo proyecto ya corre en otra terminal. | Cerrar el otro proceso. Si cambias de puerto, agrégalo al CORS de la API. |
| Cambié `.env` y sigue llamando a la URL anterior | Vite lee `.env` solo al arrancar, y solo expone las variables que empiezan con `VITE_`. | Reiniciar `npm run dev`; el nombre debe ser `VITE_API_URL`. |
| `Error: Calling setState synchronously within an effect can trigger cascading renders` (`react-hooks/set-state-in-effect`) | `setCargando(true)` o `setError(null)` al empezar el `useEffect`. | Calcular el estado como en `useCuentas`, o cambiarlo en el evento que cambia el filtro. |
| `React Hook useEffect has a missing dependency: 'titular'. Either include it or remove the dependency array` (`react-hooks/exhaustive-deps`) | El efecto usa un valor que no está en el arreglo de dependencias. | Agregarlo; si es un objeto creado en el render, usar sus campos primitivos. |
| La lista pide la API sin parar y termina en `Demasiadas peticiones. Espera 10 s y vuelve a intentar.` | Una dependencia que cambia en cada render (objeto o arreglo creado en el render) o un efecto sin arreglo de dependencias. | Dependencias primitivas, como en `useCuentas`. |
| `error TS1484: 'Cuenta' is a type and must be imported using a type-only import when 'verbatimModuleSyntax' is enabled.` | Se importó un tipo como si fuera un valor (la plantilla trae `verbatimModuleSyntax`). | `import type { Cuenta } from './api/cuentas';` |
| `error TS1294: This syntax is not allowed when 'erasableSyntaxOnly' is enabled.` | Un `enum` o `constructor(public status: number)`, que la plantilla no permite. | Tipo unión (`'Ahorro' \| 'Corriente'`) y campos declarados aparte, como en `ApiError`. |
| `ReferenceError: document is not defined` en `npm test` | Vitest corre sin jsdom. | `test: { environment: 'jsdom' }` en `vite.config.ts` y `npm install -D jsdom`. |

## Cómo lo explico al evaluador
- Separé la app en capas: `api/cuentas.ts` es el único lugar con `fetch` (tipos iguales a los DTO, URL desde `VITE_API_URL` y todos los errores traducidos a un `ApiError`), el hook `useCuentas` maneja el estado del listado y los componentes solo pintan y llaman.
- En el hook, `useEffect` depende de los valores del filtro y su cleanup cancela la petición con `AbortController`: una respuesta lenta no pisa a la nueva y `StrictMode` no deja peticiones colgadas.
- El formulario valida con las mismas reglas que la API para responder al instante, pero la API manda: los 400 se pintan bajo cada campo, el 409 bajo el número de cuenta y el 429 dice cuántos segundos esperar.
- Lo probé con Vitest y Testing Library con `fetch` simulado (lista, errores, formulario y cancelación) y contra la API 09 real; sin librerías de UI ni de estado, solo `useState` y `useEffect`.

## Comandos
```bash
# Terminal 1: la API del proyecto 09 en http://localhost:5090 (su CORS ya permite http://localhost:5173)
cd 09-api-nivel-produccion
dotnet run --project src/Cuentas.Api

# Terminal 2: el front en http://localhost:5173
cd 30-react-consumo-api
npm install
cp .env.example .env        # opcional (PowerShell: Copy-Item .env.example .env); sin .env usa http://localhost:5090
npm run dev
npm run build               # tsc -b + vite build -> dist/
npm run lint                # ESLint con las reglas de hooks
npm test                    # 29 tests con Vitest (no necesitan la API)

# Crear un proyecto igual desde cero (probado con create-vite 9.4: React 19.3, Vite 8.4, TypeScript 6.0)
npm create vite@latest banco-react -- --template react-ts --eslint --no-immediate
cd banco-react
npm install
npm install -D vitest jsdom @testing-library/react @testing-library/dom @testing-library/user-event @testing-library/jest-dom
```
