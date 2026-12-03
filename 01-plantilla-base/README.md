# 01 - Plantilla base (.NET 8, Clean Architecture sencilla)

Solución lista para clonar y empezar a trabajar en menos de 5 minutos: CRUD completo de `Producto` con capas, EF Core (SQLite, InMemory o SQL Server con un switch), FluentValidation, patrón Result, ProblemDetails, Serilog, CORS, health check, Swagger y tests. Con `nueva-entidad.ps1` se crea otra entidad completa en segundos.

## Enunciado

> Construye una API REST para administrar los productos que vende un banco (talonarios, tarjetas, tokens):
> - Listar (con filtro opcional por nombre), consultar por id, crear, actualizar y eliminar.
> - Validaciones: nombre obligatorio (máx. 100), precio mayor que cero, stock no negativo.
> - No se permiten dos productos con el mismo nombre.
> - Respuestas con los códigos HTTP correctos y errores en un formato uniforme.
> - Entity Framework Core con SQL Server, pruebas unitarias y al menos una prueba de integración.

## Copiar y pegar en 6 pasos

1. Copia la carpeta `01-plantilla-base` a tu carpeta de trabajo y renombra la solución (comandos exactos en [PASOS-RAPIDOS.md](PASOS-RAPIDOS.md)).
2. Comprueba que todo está bien: `dotnet test` (12 tests en verde) y `dotnet run --project src/Api` → Swagger en `http://localhost:5010/swagger`.
3. Crea tu entidad: `.\nueva-entidad.ps1 Cuenta` (PowerShell) o `./nueva-entidad.sh Cuenta` (Git Bash). Crea 11 archivos, agrega el `DbSet` en `AppDbContext.cs` y registra repositorio y servicio en `Program.cs`.
4. Ajusta los campos donde dice `CAMBIA AQUÍ`: entidad (`src/Domain/Entities/Cuenta.cs`), DTOs, validador, configuración EF, mapeo en el servicio y datos de los tests.
5. Si la prueba exige SQL Server: en `src/Api/appsettings.json` pon `"Proveedor": "SqlServer"`, ajusta la cadena y crea la migración: `dotnet ef migrations add AgregaCuenta -p src/Infrastructure -s src/Api -o Persistence/Migrations` (la app la aplica sola al arrancar).
6. `dotnet build` y `dotnet test`. Cuando ya no necesites el ejemplo, borra los archivos de `Producto` (los de la tabla de abajo) y sus dos líneas en `Program.cs` y `AppDbContext.cs`.

Sin el script: copia los 11 archivos de Producto, renombra `Producto` → `Cuenta` y `Productos` → `Cuentas` (respetando mayúsculas), agrega `public DbSet<Cuenta> Cuentas => Set<Cuenta>();` en `AppDbContext.cs` y en `Program.cs` el `using Application.Cuentas;` y los dos `AddScoped`.

## Archivos clave

| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Api/Program.cs](src/Api/Program.cs) | Arranque: Serilog, switch de BD, DI, Swagger, errores, CORS, health check | Registrar servicios nuevos (el script lo hace) |
| [src/Api/Controllers/ProductosController.cs](src/Api/Controllers/ProductosController.cs) | Endpoints CRUD; traduce HTTP ↔ servicio | Nombre de la clase = ruta |
| [src/Api/Common/ResultExtensions.cs](src/Api/Common/ResultExtensions.cs) | Convierte un `Error` en 400 / 404 / 409 con ProblemDetails | Agregar tipos de error nuevos (ej. 422) |
| [src/Api/Common/GlobalExceptionHandler.cs](src/Api/Common/GlobalExceptionHandler.cs) | Excepciones no controladas → log + 500 ProblemDetails | Mensaje al cliente |
| [src/Api/appsettings.json](src/Api/appsettings.json) | Proveedor de BD, cadenas, CORS, Serilog | `Proveedor`, cadena `SqlServer`, `Cors:Origenes` |
| [src/Application/Common/Result.cs](src/Application/Common/Result.cs) | Patrón Result (`EsExito`, `Valor`, `Error`) | Nada |
| [src/Application/Productos/ProductoService.cs](src/Application/Productos/ProductoService.cs) | Lógica de negocio: valida, regla de nombre único, guarda | Reglas y mapeo DTO → entidad |
| [src/Application/Productos/ProductoValidator.cs](src/Application/Productos/ProductoValidator.cs) | Reglas de FluentValidation | Una regla por campo |
| [src/Application/Productos/ProductoDtos.cs](src/Application/Productos/ProductoDtos.cs) | Contratos JSON de entrada y salida | Campos |
| [src/Application/Productos/IProductoRepository.cs](src/Application/Productos/IProductoRepository.cs) | Contrato de acceso a datos | Regla de unicidad |
| [src/Domain/Entities/Producto.cs](src/Domain/Entities/Producto.cs) | Entidad | Campos |
| [src/Infrastructure/Persistence/AppDbContext.cs](src/Infrastructure/Persistence/AppDbContext.cs) | DbContext | Un `DbSet` por entidad (el script lo hace) |
| [src/Infrastructure/Persistence/Configurations/ProductoConfiguration.cs](src/Infrastructure/Persistence/Configurations/ProductoConfiguration.cs) | Mapeo EF: tabla, largos, precisión, índices | Columnas |
| [src/Infrastructure/Repositories/ProductoRepository.cs](src/Infrastructure/Repositories/ProductoRepository.cs) | Consultas con EF Core | Filtros |
| [src/Infrastructure/Persistence/DatosSemilla.cs](src/Infrastructure/Persistence/DatosSemilla.cs) | Datos de ejemplo al arrancar | Datos |
| [tests/Tests/Productos/ProductoServiceTests.cs](tests/Tests/Productos/ProductoServiceTests.cs) | Unitarios del servicio (Moq + validadores reales) | DTO válido de tu entidad |
| [tests/Tests/Productos/ProductosApiTests.cs](tests/Tests/Productos/ProductosApiTests.cs) | Integración por HTTP con WebApplicationFactory | Ruta y DTO |
| [tests/Tests/Common/ApiFactory.cs](tests/Tests/Common/ApiFactory.cs) | Levanta la API en memoria con EF InMemory | Nada |
| [nueva-entidad.ps1](nueva-entidad.ps1) / [nueva-entidad.sh](nueva-entidad.sh) | Generan una entidad completa copiando el patrón de Producto | Nada |
| [src/Api/Api.http](src/Api/Api.http) | Requests listos para probar desde VS / VS Code | Puerto |

### Cómo está armada

```
Api ──────────► Application ──────────► Domain
 │  (controllers,   (servicios, DTOs,      (entidades,
 │   Program.cs)     validadores, Result,   sin dependencias)
 │                   interfaces de repos)
 └──────────► Infrastructure ──► Application
              (AppDbContext, repositorios EF, migraciones)
```

Flujo de un request: `ProductosController` → `ProductoService` (valida y aplica reglas) → `IProductoRepository` → `AppDbContext`. El servicio devuelve `Result`; el controller lo convierte en 200/201/204 o en 400/404/409 con `this.Problema(...)`.

### Switch de base de datos (`BaseDeDatos:Proveedor`)

| Proveedor | Necesita | Cómo crea las tablas | Para qué |
|---|---|---|---|
| `Sqlite` (por defecto) | nada (crea `src/Api/app.db`) | `EnsureCreated()` | arrancar en segundos |
| `InMemory` | nada | `EnsureCreated()` (se borra al reiniciar) | demos y tests |
| `SqlServer` | SQL Server o LocalDB | `Migrate()` con las migraciones de `Persistence/Migrations` | lo que pida la prueba |

## Si da error

| Error | Causa | Solución |
|---|---|---|
| `Unable to resolve service for type 'Application.Cuentas.ICuentaService' while attempting to activate 'Api.Controllers.CuentasController'` | El servicio no está registrado | Agrega `builder.Services.AddScoped<ICuentaService, CuentaService>();` (y el repositorio) en `Program.cs` |
| `SQLite Error 1: 'no such table: Cuentas'` | `app.db` se creó antes de la entidad y `EnsureCreated` no agrega tablas | Borra `src/Api/app.db` y vuelve a correr (el script lo borra solo) |
| `Cannot create a DbSet for 'Cuenta' because this type is not included in the model for the context` | Falta el `DbSet` en `AppDbContext` | Agrega `public DbSet<Cuenta> Cuentas => Set<Cuenta>();` |
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | Proveedor `SqlServer` sin servidor disponible o cadena mal escrita | Revisa `ConnectionStrings:SqlServer`, corre `sqllocaldb start MSSQLLocalDB` o vuelve a `Sqlite` |
| `Invalid object name 'Productos'` | Con SQL Server la migración no está en la DLL (se creó y no se recompiló) | `dotnet build` y vuelve a correr; o `dotnet ef database update -p src/Infrastructure -s src/Api` |
| `Your startup project 'Infrastructure' doesn't reference Microsoft.EntityFrameworkCore.Design` | Se corrió `dotnet ef` sin `-s src/Api` | Usa siempre `-p src/Infrastructure -s src/Api` |
| `nueva-entidad.ps1 cannot be loaded because running scripts is disabled on this system` | Política de ejecución de PowerShell | `powershell -ExecutionPolicy Bypass -File .\nueva-entidad.ps1 Cuenta` |
| `Failed to bind to address http://127.0.0.1:5010: address already in use` | Ya hay otra instancia corriendo | Ciérrala o cambia el puerto en `Properties/launchSettings.json` |
| `...has been blocked by CORS policy` (desde Angular o React) | El origen del frontend no está permitido | Agrega el origen exacto en `Cors:Origenes` de `appsettings.json` |
| `The ConnectionString property has not been initialized` | La cadena `SqlServer` no existe o tiene otro nombre | Revisa el nombre en `ConnectionStrings` |

## Cómo lo explico al evaluador

- Separé la solución en cuatro capas: Domain (entidades), Application (reglas, validaciones y contratos), Infrastructure (EF Core) y Api (HTTP). Las dependencias apuntan hacia adentro, así la lógica no depende de la base de datos.
- Los errores esperados (validación, no encontrado, duplicado) viajan como `Result` y el controller los traduce a 400, 404 o 409 con ProblemDetails; las excepciones quedan para lo inesperado y las atrapa un manejador global que registra el error y responde 500 sin exponer detalles.
- La base de datos se elige en `appsettings.json`: SQLite para arrancar sin instalar nada, SQL Server con migraciones para la versión real e InMemory para los tests de integración.
- Probé el servicio con tests unitarios (Moq para el repositorio y validadores reales) y la API completa con `WebApplicationFactory`.

## Comandos

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/Api                  # http://localhost:5010/swagger
curl http://localhost:5010/health

./nueva-entidad.sh Cuenta                     # Git Bash / Linux / Mac
powershell -ExecutionPolicy Bypass -File .\nueva-entidad.ps1 Cuenta   # Windows

# Solo con "Proveedor": "SqlServer"
dotnet ef migrations add AgregaCuenta -p src/Infrastructure -s src/Api -o Persistence/Migrations
dotnet ef database update -p src/Infrastructure -s src/Api
```
