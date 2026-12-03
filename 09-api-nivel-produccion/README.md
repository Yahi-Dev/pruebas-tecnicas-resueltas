# 09 - API nivel producción

## Enunciado
> Crea una API de cuentas lista para producción: errores con ProblemDetails, patrón Result, Options pattern, logs con Serilog, health checks, caché con IMemoryCache, versionado, rate limiting, CORS, paginación y filtros, y Dockerfile con docker-compose que levante SQL Server.

API en `http://localhost:5090/api/v1/cuentas` (Swagger en `/swagger`). Con `dotnet run` usa SQLite (no instala nada); con `docker compose up` usa SQL Server 2022 en un contenedor. El proyecto 30 (React) consume esta misma API.

| Pieza | Dónde está | Qué hace |
|---|---|---|
| ProblemDetails | `Program.cs` PASO 5, `GlobalExceptionHandler.cs` | Todos los errores (400, 404, 409, 429, 500 y rutas que no existen) salen como `application/problem+json` con `traceId`. |
| Patrón Result | `Application/Comun/Result.cs`, `ErroresCuenta.cs` | El servicio devuelve "no existe" o "duplicado" sin lanzar excepciones; el controller lo traduce a 404/409 con un `codigo`. |
| Options validadas | `Configuracion/Opciones.cs` | Paginación, caché, rate limit y CORS salen de `appsettings.json`; si un valor está mal, la API no arranca. |
| Serilog | `Program.cs` PASO 1, `appsettings.json` | Consola y archivo diario en `logs/` (7 días), una línea por petición; los health checks no llenan el log. |
| Health checks | `Program.cs` PASO 9 | `/health` (el proceso responde) y `/health/ready` (además conecta a la base). |
| IMemoryCache | `CuentaService.ObtenerPorIdAsync` | El GET por id se guarda 60 s; el PUT y el DELETE borran la clave. |
| Versionado | `AddVersionadoConSwagger`, `[ApiVersion("1.0")]` | Versión en la URL (`/api/v1/...`), cabecera `api-supported-versions` y un documento de Swagger por versión. |
| Rate limiting | `AddRateLimitingPorIp` | 100 peticiones cada 10 s por IP; al pasarse, 429 con `Retry-After`. Los health checks no cuentan. |
| CORS | `AddCorsFrontends` | Solo `http://localhost:5173` (Vite/React) y `http://localhost:4200` (Angular). |
| Paginación y filtros | `CuentaService.ListarAsync` | `?pagina=1&tamanoPagina=10&titular=mar&tipo=Ahorro&activa=true`, máximo 50 por página. |
| Docker | `Dockerfile`, `docker-compose.yml` | Imagen en dos etapas (SDK para compilar, aspnet para correr) y SQL Server 2022 con health check. |

Respuesta del listado (el front lee estos nombres tal cual):
```json
{ "items": [ { "id": 1, "numeroCuenta": "1000000001", "titular": "María Fernández", "tipo": "Ahorro",
               "saldo": 25000.00, "activa": true, "fechaCreacion": "2026-12-03T12:37:44.28Z" } ],
  "pagina": 1, "tamanoPagina": 10, "totalRegistros": 12, "totalPaginas": 2 }
```

## Copiar y pegar en 8 pasos
1. Crea el proyecto (`dotnet new webapi`) y agrega los paquetes del [Cuentas.Api.csproj](src/Cuentas.Api/Cuentas.Api.csproj): Asp.Versioning.Mvc + ApiExplorer 8.1.0, EF Core Sqlite/SqlServer 8.0.34, HealthChecks.EntityFrameworkCore, Serilog.AspNetCore y Swashbuckle.
2. Copia la carpeta `Configuracion/` completa (Options, CORS, rate limiting, versionado + Swagger, manejador de errores y respuesta de health).
3. Copia `Application/Comun/` (Result y PaginaResultado): sirven igual para cualquier entidad.
4. Copia `Domain/`, `Infrastructure/` y `Application/Cuentas/`, y cambia la entidad, los DTOs y los filtros por los de tu enunciado (`// CAMBIA AQUÍ`).
5. Copia `Controllers/CuentasController.cs` y cambia el recurso de la ruta.
6. Copia `Program.cs` tal cual: el orden de los middlewares importa (log → errores → CORS → rate limiting → endpoints).
7. Copia las secciones de `appsettings.json` (Database, ConnectionStrings, Paginacion, Cache, RateLimit, Cors, Serilog).
8. Copia `Dockerfile`, `.dockerignore` y `docker-compose.yml` a la raíz y cambia el nombre del `.csproj` y de la `.dll`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Cuentas.Api/Program.cs](src/Cuentas.Api/Program.cs) | Arranque en 9 pasos: Serilog, Options, base, controllers con enums como texto, ProblemDetails, versionado, CORS, rate limit, health. | Nada, salvo el servicio que registras. |
| [src/Cuentas.Api/Configuracion/ExtensionesServicios.cs](src/Cuentas.Api/Configuracion/ExtensionesServicios.cs) | `AddOpcionesValidadas`, `AddCorsFrontends`, `AddRateLimitingPorIp` (429 con ProblemDetails) y `AddVersionadoConSwagger`. | Cada método se copia suelto. |
| [src/Cuentas.Api/Configuracion/Opciones.cs](src/Cuentas.Api/Configuracion/Opciones.cs) | Una clase por sección de `appsettings.json` con `[Range]` y `[Required]`. | Rangos permitidos. |
| [src/Cuentas.Api/Configuracion/GlobalExceptionHandler.cs](src/Cuentas.Api/Configuracion/GlobalExceptionHandler.cs) | `IExceptionHandler`: registra el error completo y responde 500 solo con el `traceId`. | El texto del `Detail`. |
| [src/Cuentas.Api/Application/Cuentas/CuentaService.cs](src/Cuentas.Api/Application/Cuentas/CuentaService.cs) | Listar con filtros y paginación, obtener con caché, crear sin duplicados, actualizar y borrar invalidando la caché. | Filtros y reglas de negocio. |
| [src/Cuentas.Api/Application/Cuentas/CuentaDtos.cs](src/Cuentas.Api/Application/Cuentas/CuentaDtos.cs) | DTOs con validaciones; `[ApiController]` responde 400 solo. | Campos y mensajes. |
| [src/Cuentas.Api/Application/Comun/Result.cs](src/Cuentas.Api/Application/Comun/Result.cs) | `Result` y `Result<T>` con conversiones implícitas (`return dto;` o `return ErroresCuenta.NoEncontrada(id);`). | Tipos de error si necesitas otro código HTTP. |
| [src/Cuentas.Api/Controllers/CuentasController.cs](src/Cuentas.Api/Controllers/CuentasController.cs) | 5 endpoints; `Problema()` traduce el `Error` a ProblemDetails con `codigo`. | Ruta y recurso. |
| [src/Cuentas.Api/Infrastructure/BaseDeDatosExtensions.cs](src/Cuentas.Api/Infrastructure/BaseDeDatosExtensions.cs) | Switch Sqlite/SqlServer, `EnableRetryOnFailure`, `EnsureCreated` y 12 cuentas semilla. | Datos semilla. |
| [src/Cuentas.Api/appsettings.json](src/Cuentas.Api/appsettings.json) | Proveedor de base, cadenas de conexión, límites, orígenes de CORS y Serilog. | Valores de tu entorno. |
| [Dockerfile](Dockerfile) / [docker-compose.yml](docker-compose.yml) | Imagen de la API (puerto 8080, usuario sin root) y SQL Server 2022 en `localhost,14330`. | Contraseña de `sa` y nombre de la `.dll`. |
| [src/Cuentas.Api/Cuentas.Api.http](src/Cuentas.Api/Cuentas.Api.http) | Una petición por cada caso: listado, filtros, 404, 201, 409, 400, PUT y DELETE. | Ids y datos. |
| [tests/Cuentas.Api.Tests/](tests/Cuentas.Api.Tests/) | 30 tests de integración con `WebApplicationFactory` y SQLite en memoria. | Tus casos. |

Por qué `EnsureCreated` y no migraciones: crea la base y las tablas en un paso, sin archivos de migración, y alcanza para una prueba o una demo. En un proyecto real va `dotnet ef migrations add Inicial` y `Database.Migrate()` (o el script SQL en el pipeline), porque `EnsureCreated` no sabe modificar una base que ya existe.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `OptionsValidationException: DataAnnotation validation failed for 'PaginacionOptions' members: 'TamanoPorDefecto'...` al arrancar | Un valor de `appsettings.json` está fuera de rango. | Corregir el valor que dice el mensaje. Es a propósito: mejor que no arranque a que falle con tráfico. |
| `The constraint reference 'apiVersion' could not be resolved to a type` | Falta `.AddMvc()` después de `AddApiVersioning`. | Usar `AddVersionadoConSwagger()` tal como está. |
| Swagger: `Failed to load API definition. Fetch error: Not Found /swagger/v1/swagger.json` | El nombre del documento no coincide con el grupo de la versión. | `GroupNameFormat = "'v'VVV"` y `ConfigurarSwaggerOptions`, que crea un documento por versión. |
| Navegador: `blocked by CORS policy: No 'Access-Control-Allow-Origin' header is present` | El origen del front no está en `Cors:OrigenesPermitidos`. | Agregar el origen exacto (esquema, host y puerto) en `appsettings.json`. |
| 429 Too Many Requests mientras pruebas | Más de 100 peticiones en 10 segundos desde la misma IP. | Subir `RateLimit:PermisosPorVentana` en `appsettings.Development.json`. |
| `An error occurred when configuring the exception handler middleware` | Falta `AddProblemDetails()`. | `builder.Services.AddProblemDetails();` antes de `Build()`. |
| `The logger is already frozen` en los tests | Se usó `CreateBootstrapLogger()` y hay varias `WebApplicationFactory`. | Configurar Serilog con `builder.Host.UseSerilog((contexto, servicios, logger) => ...)` como en `Program.cs`. |
| 500 `Cannot insert duplicate key row ... IX_Cuentas_NumeroCuenta` | Dos POST con el mismo número a la vez: los dos pasaron el `AnyAsync`. | El índice único protege los datos; si piden 409 también en ese caso: `catch (DbUpdateException)` y devolver `ErroresCuenta.NumeroDuplicado`. |
| `SQLite Error 1: 'no such table: Cuentas'` | La base `cuentas.db` es de una versión anterior del modelo. | Borrar `src/Cuentas.Api/cuentas.db` y volver a correr. |
| El contenedor de SQL Server se apaga solo | La contraseña de `sa` no cumple la política de SQL Server. | Usar 8+ caracteres con mayúscula, minúscula, número y símbolo; ver `docker compose logs sqlserver`. |
| `A network-related or instance-specific error occurred` desde el contenedor de la API | La cadena apunta a `localhost`, que dentro del contenedor es el propio contenedor. | `Server=sqlserver,1433` (el nombre del servicio y el puerto interno). |
| `docker compose up` termina pero `localhost:5090` no responde | La imagen escucha en el 8080. | Mapear `"5090:8080"` como en `docker-compose.yml`. |
| El `publish` en Docker falla con rutas de Windows (`C:\Users\...`) | Se copiaron `bin/` y `obj/` al contexto del build. | Dejar el `.dockerignore` junto al `Dockerfile`. |

## Cómo lo explico al evaluador
- Todos los errores salen con el mismo formato, ProblemDetails con `traceId`: los de negocio vienen del patrón Result (404 y 409 con un `codigo` que el front puede usar), las validaciones las responde `[ApiController]` con 400 y lo inesperado lo atrapa un `IExceptionHandler` que registra todo y no le muestra detalles al cliente.
- La configuración usa Options validadas al arrancar: si un valor está mal, la API no levanta, en vez de fallar en producción en medio de una petición.
- Para proteger el servicio puse rate limiting por IP con 429 y `Retry-After`, CORS solo para los front conocidos, paginación con tamaño máximo y caché del GET por id que se invalida en el PUT y el DELETE.
- Para operarla dejé logs estructurados con Serilog, `/health` y `/health/ready` para el orquestador, versionado en la URL para no romper clientes y Docker en dos etapas con SQL Server en compose; hay 30 tests de integración que levantan la API completa.

## Comandos
```bash
cd 09-api-nivel-produccion
dotnet build ApiNivelProduccion.sln
dotnet test ApiNivelProduccion.sln               # 30 tests (SQLite en memoria)
dotnet test --filter "FullyQualifiedName~InfraestructuraTests"

dotnet run --project src/Cuentas.Api             # http://localhost:5090/swagger con SQLite
dotnet run --project src/Cuentas.Api -- --Database:Provider=SqlServer   # contra LocalDB

docker compose up --build                        # API + SQL Server 2022 → http://localhost:5090/swagger
docker compose logs -f api                       # ver los logs de Serilog
docker compose down -v                           # apaga y borra la base del contenedor
```
