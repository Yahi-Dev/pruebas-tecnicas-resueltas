# 23 - Clean Architecture

## Enunciado
> La API de cuentas en capas (Domain, Application, Infrastructure, Api), explicando por qué cada cosa va en cada capa.
> - Abrir una cuenta con un depósito mínimo según el tipo, depositar, retirar sin dejar el saldo negativo, ver el detalle con los últimos movimientos y listar con filtro y paginación.
> - Las reglas del negocio no pueden depender de la base de datos ni de la web.
> - Errores con el código HTTP correcto: 400 (formato), 404 (no existe) y 422 (regla del negocio).
> - Tests que prueben cada capa y que la regla de dependencias se cumpla.

API en el puerto 5230: cuatro proyectos más uno de tests (27 tests). Son los mismos casos de uso que el proyecto 21, que los resuelve en un solo proyecto con MediatR. Aquí se separan por capas con un servicio normal.

### Las capas y hacia dónde apuntan
```text
Cuentas.Api ──────────────► Cuentas.Application ──────────► Cuentas.Domain
(controllers,               (casos de uso, DTOs,            (Cuenta, Movimiento y sus reglas;
 ManejadorErrores,           validadores e                   sin paquetes ni referencias)
 Program.cs)                 ICuentaRepository)
     │                                ▲
     │ solo para registrarla          │ implementa ICuentaRepository
     ▼                                │
Cuentas.Infrastructure ───────────────┘
(AppDbContext, CuentaRepository, configuraciones de EF Core, migraciones)
```
La regla: las referencias apuntan hacia adentro, hacia Domain. Lo que más cambia (la web, la base de datos) depende de lo que menos cambia (las reglas del negocio), nunca al revés.

### Qué va en cada capa y por qué
| Capa | Qué tiene | Por qué va ahí | Lo que NO puede tener |
|---|---|---|---|
| Domain | `Cuenta` (`Abrir`, `Depositar`, `Retirar`), `Movimiento`, los enums y `ReglaDeNegocioException`. | Son las reglas del negocio: depósito mínimo y saldo nunca negativo. Se cumplen igual desde la API, un job o un test. | EF Core, ASP.NET Core, FluentValidation, atributos de base de datos. |
| Application | `CuentaService` (los casos de uso), DTOs, validadores, `ICuentaRepository` y `NoEncontradoException`. | Orquesta: valida el formato, busca, le pide el cambio al dominio, guarda y devuelve un DTO. Lo que necesita de la base lo pide con una interfaz. | `DbContext`, `IActionResult`, status codes. |
| Infrastructure | `AppDbContext`, configuraciones con Fluent API, `CuentaRepository`, migraciones y datos de ejemplo. | Es el detalle técnico de cómo se guarda. Cambiar SQLite por SQL Server no toca las capas de adentro. | Controllers ni reglas del negocio. |
| Api | `CuentasController`, `ManejadorErrores` y `Program.cs`. | Lo de HTTP: rutas, verbos, 201 con `Location` y excepciones convertidas en 400, 404 y 422. `Program.cs` es el único lugar que une todas las capas (composition root). | Consultas a la base ni reglas. |

### Cómo viaja una petición
```text
POST /api/cuentas/3/retiros   { "monto": 5000 }
  Api             CuentasController.Retirar -> servicio.RetirarAsync(3, datos)
  Application     CuentaService: valida el formato (400) y busca la cuenta con ICuentaRepository (404)
  Infrastructure  CuentaRepository hace la consulta con EF Core
  Domain          cuenta.Retirar(5000): "Saldo insuficiente..." -> ReglaDeNegocioException, no se guarda nada
  Api             ManejadorErrores: ReglaDeNegocioException -> 422 con ProblemDetails y traceId
```

### Dónde va cada validación
| Qué se revisa | Dónde | Respuesta |
|---|---|---|
| Formato: obligatorio, largo, enum, monto positivo, 2 decimales | Validador de Application (FluentValidation) | 400 con un error por campo |
| Que la cuenta exista | `CuentaService` (Application) | 404 |
| Depósito mínimo, monto positivo, saldo suficiente | `Cuenta` (Domain) | 422 |
| Número de cuenta único | Base de datos (índice único configurado en Infrastructure) | 500, o 409 si se atrapa |

El monto positivo está en los dos lugares a propósito: el validador da un 400 claro y la entidad es la última defensa si alguien la usa sin pasar por el validador.

### Cómo se hace cumplir la regla
- El compilador: Domain no tiene referencias, así que un `using Microsoft.EntityFrameworkCore;` ahí no compila. Si Application referencia a Infrastructure, el build falla por referencia circular.
- [CapasTests.cs](tests/Cuentas.Tests/Arquitectura/CapasTests.cs), para lo que el compilador deja pasar: revisa con `GetReferencedAssemblies()` qué usa de verdad cada capa, y que ningún controller reciba algo que no sea de Application (Api referencia a Infrastructure, así que un controller podría pedir el `DbContext` y compilaría igual).

### Cuándo vale la pena y cuándo es sobreingeniería
| Vale la pena | Es sobreingeniería |
|---|---|
| Un sistema que va a vivir años y crecer, con reglas que cambian, como uno bancario. | Un CRUD sin reglas: una sola API con carpetas alcanza. |
| Reglas importantes que hay que probar sin base de datos (saldos, límites, comisiones). | Interfaces "por si acaso" para todo, o un repositorio genérico encima de EF Core que solo repite `DbSet`. |
| Varias entradas a las mismas reglas: API, job, consola. | Más proyectos que casos de uso: cuatro proyectos para tres endpoints. |
| Cambiar la base o un servicio externo sin tocar la lógica. | Mapear entre cuatro modelos casi iguales sin que haga falta. |

En una prueba de 90 minutos: si piden capas, parto de [01-plantilla-base](../01-plantilla-base), que ya viene armada así con Productos. Si no las piden, una API con carpetas por funcionalidad, y digo cuándo la separaría.

### Variante sin repositorio: `IAppDbContext`
Otra forma muy usada: Application expone el `DbContext` como interfaz y los casos de uso escriben LINQ directo.
```csharp
// Application/Abstracciones/IAppDbContext.cs  (Application necesita el paquete Microsoft.EntityFrameworkCore)
public interface IAppDbContext
{
    DbSet<Cuenta> Cuentas { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

// Infrastructure: el DbContext la implementa y se registra con las dos caras.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext { ... }
services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
```
Menos código, pero Application pasa a depender de EF Core (en `CapasTests.cs` habría que permitir `Microsoft.EntityFrameworkCore` en Application) y los casos de uso se prueban con una base en memoria, porque simular un `DbSet` con Moq es engorroso. Aquí elegí el repositorio: Application queda limpia y se prueba con Moq. Las dos son válidas; lo importante es saber decir por qué se eligió una.

### Preguntas típicas
- **¿Clean, Onion y Hexagonal son lo mismo?** Es la misma idea con otros nombres: el dominio en el centro y las dependencias hacia adentro. `ICuentaRepository` es un puerto y `CuentaRepository`, un adaptador.
- **¿Por qué la interfaz está en Application y la clase en Infrastructure?** Es la inversión de dependencias: el que usa la interfaz es el dueño de la interfaz. Si estuviera junto a EF Core, Application tendría que referenciar a Infrastructure.
- **¿EF Core no es ya un repositorio y un Unit of Work?** Sí: `DbSet` es un repositorio y `SaveChanges` es la unidad de trabajo. La interfaz se agrega para que Application no dependa de EF Core y se pueda simular; si eso no importa, la variante `IAppDbContext` es válida.
- **¿Por qué Api referencia a Infrastructure?** Solo para registrarla en `Program.cs` (composition root). Los controllers no la usan, y el test de arquitectura lo revisa.
- **¿Por qué no devolver la entidad?** La API devuelve DTOs: se puede cambiar la tabla sin romper a los clientes y no se expone de más, como todos los movimientos.

### Migraciones con varios proyectos
Las migraciones viven en Infrastructure (`--project`), pero `dotnet ef` necesita arrancar la app para leer la cadena de conexión: el proyecto de inicio es Api (`--startup-project`), que además lleva el paquete `Microsoft.EntityFrameworkCore.Design`. Al arrancar, `Program.cs` aplica las migraciones pendientes y siembra tres cuentas si la base está vacía.

### Relación con otros proyectos
- [01-plantilla-base](../01-plantilla-base): la misma estructura con Productos. Devuelve `Result` en vez de lanzar excepciones; las dos formas sirven.
- [21-cqrs-mediatr](../21-cqrs-mediatr): los mismos casos de uso con CQRS en un solo proyecto.
- [24-ddd-dominio-rico](../24-ddd-dominio-rico): Domain llevado más lejos: value object `Dinero`, `Transferir` y domain events.
- [25-testing-completo](../25-testing-completo): testing a fondo.

## Copiar y pegar en 7 pasos
1. Solución y proyectos (borra los `Class1.cs`):
   ```bash
   dotnet new sln -n CleanArchitecture
   dotnet new classlib -n Cuentas.Domain -o src/Cuentas.Domain -f net8.0
   dotnet new classlib -n Cuentas.Application -o src/Cuentas.Application -f net8.0
   dotnet new classlib -n Cuentas.Infrastructure -o src/Cuentas.Infrastructure -f net8.0
   dotnet new webapi -n Cuentas.Api -o src/Cuentas.Api -f net8.0 --use-controllers
   dotnet new xunit -n Cuentas.Tests -o tests/Cuentas.Tests -f net8.0
   dotnet sln add src/Cuentas.Domain src/Cuentas.Application src/Cuentas.Infrastructure src/Cuentas.Api tests/Cuentas.Tests
   ```
2. Referencias. Aquí queda fijada la regla de dependencias:
   ```bash
   dotnet add src/Cuentas.Application reference src/Cuentas.Domain
   dotnet add src/Cuentas.Infrastructure reference src/Cuentas.Application
   dotnet add src/Cuentas.Api reference src/Cuentas.Application src/Cuentas.Infrastructure
   dotnet add tests/Cuentas.Tests reference src/Cuentas.Api
   ```
3. Paquetes:
   ```bash
   dotnet add src/Cuentas.Application package FluentValidation.DependencyInjectionExtensions --version 11.12.0
   dotnet add src/Cuentas.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34
   dotnet add src/Cuentas.Api package Microsoft.EntityFrameworkCore.Design --version 8.0.34
   dotnet add tests/Cuentas.Tests package Microsoft.AspNetCore.Mvc.Testing --version 8.0.34
   dotnet add tests/Cuentas.Tests package Moq --version 4.20.72
   dotnet add tests/Cuentas.Tests package FluentAssertions --version 7.2.2
   ```
4. Copia el código capa por capa: `Comun/` y `Cuentas/` de Domain; `Abstracciones/`, `Comun/`, `Cuentas/` y `DependencyInjection.cs` de Application; `Datos/` (sin `Migraciones/`), `Repositorios/` y `DependencyInjection.cs` de Infrastructure; `Controllers/` y `Errores/` de Api.
5. En `Program.cs`, los `PASO 1` a `PASO 3`, `app.UseExceptionHandler()` y `public partial class Program { }` al final. En `appsettings.json`, `ConnectionStrings:Cuentas` y la línea de `ExceptionHandlerMiddleware`.
6. La migración inicial (con `dotnet-ef` instalado):
   ```bash
   dotnet ef migrations add Inicial --project src/Cuentas.Infrastructure --startup-project src/Cuentas.Api --output-dir Datos/Migraciones
   ```
7. Los tests: empieza por [CapasTests.cs](tests/Cuentas.Tests/Arquitectura/CapasTests.cs) (cuida la regla) y [CuentaTests.cs](tests/Cuentas.Tests/Dominio/CuentaTests.cs) (las reglas del negocio, sin base ni mocks).

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [Domain/Cuentas/Cuenta.cs](src/Cuentas.Domain/Cuentas/Cuenta.cs) | La entidad con sus reglas: `Abrir` con el mínimo por tipo, `Depositar` y `Retirar` sin saldo negativo. Setters privados. | Las reglas y los mínimos (`CAMBIA AQUÍ`). |
| [Domain/Cuentas/Movimiento.cs](src/Cuentas.Domain/Cuentas/Movimiento.cs) y [Tipos.cs](src/Cuentas.Domain/Cuentas/Tipos.cs) | El movimiento (solo lo crea `Cuenta`) y los enums. | Campos. |
| [Domain/Comun/ReglaDeNegocioException.cs](src/Cuentas.Domain/Comun/ReglaDeNegocioException.cs) | La excepción de las reglas del negocio (422). | Nada. |
| [Application/Abstracciones/ICuentaRepository.cs](src/Cuentas.Application/Abstracciones/ICuentaRepository.cs) | Lo que los casos de uso necesitan de la base, como interfaz. | Tus métodos. |
| [Application/Cuentas/CuentaService.cs](src/Cuentas.Application/Cuentas/CuentaService.cs) | Los casos de uso: valida, busca, pide el cambio al dominio, guarda y devuelve un DTO. | Tus casos de uso. |
| [Application/Cuentas/CuentaDtos.cs](src/Cuentas.Application/Cuentas/CuentaDtos.cs) y [CuentaValidators.cs](src/Cuentas.Application/Cuentas/CuentaValidators.cs) | Entrada y salida con mapeo a mano, y validación de formato (400). | Campos y reglas de formato. |
| [Application/DependencyInjection.cs](src/Cuentas.Application/DependencyInjection.cs) | `AddApplication()`: el servicio, los validadores (mensajes en español) y el `TimeProvider`. | Tus servicios. |
| [Infrastructure/Datos/AppDbContext.cs](src/Cuentas.Infrastructure/Datos/AppDbContext.cs) y [CuentaConfiguration.cs](src/Cuentas.Infrastructure/Datos/Configuraciones/CuentaConfiguration.cs) | El `DbContext` y el mapeo con Fluent API, para que Domain no tenga atributos de EF Core. | Tablas, largos e índices. |
| [Infrastructure/Repositorios/CuentaRepository.cs](src/Cuentas.Infrastructure/Repositorios/CuentaRepository.cs) | `ICuentaRepository` con EF Core: `Include` filtrado, `LIKE` y paginación. | Tus consultas. |
| [Infrastructure/Datos/InicializadorBaseDeDatos.cs](src/Cuentas.Infrastructure/Datos/InicializadorBaseDeDatos.cs) | Aplica las migraciones y siembra tres cuentas al arrancar. | Los datos de ejemplo. |
| [Infrastructure/DependencyInjection.cs](src/Cuentas.Infrastructure/DependencyInjection.cs) | `AddInfrastructure(configuración)`: el `DbContext` y el repositorio. | El proveedor de base (`CAMBIA AQUÍ`). |
| [Api/Program.cs](src/Cuentas.Api/Program.cs) | Une las capas, ProblemDetails con `traceId`, Swagger y migraciones al arrancar. | Nada. |
| [Api/Controllers/CuentasController.cs](src/Cuentas.Api/Controllers/CuentasController.cs) | Endpoints de una línea que llaman al caso de uso. | Rutas. |
| [Api/Errores/ManejadorErrores.cs](src/Cuentas.Api/Errores/ManejadorErrores.cs) | Las excepciones de las capas de adentro convertidas en 400, 404, 422 o 500. | Tus excepciones. |
| [Api/Cuentas.Api.http](src/Cuentas.Api/Cuentas.Api.http) | Pedidos de prueba, incluidos los que fallan. | Nada. |
| [tests/Cuentas.Tests](tests/Cuentas.Tests) | Arquitectura (4), dominio sin mocks (8), casos de uso con Moq (7) y la API completa con SQLite en memoria (8). | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `Your startup project 'Cuentas.Infrastructure' doesn't reference Microsoft.EntityFrameworkCore.Design. This package is required for the Entity Framework Core Tools to work. Ensure your startup project is correct, install the package, and try again.` | `dotnet ef` sin `--startup-project`: toma como proyecto de inicio el de las migraciones. | `--project src/Cuentas.Infrastructure --startup-project src/Cuentas.Api`, con el paquete Design en Api. |
| `Some services are not able to be constructed (... Unable to resolve service for type 'Cuentas.Application.Abstracciones.ICuentaRepository' while attempting to activate 'Cuentas.Application.Cuentas.CuentaService'.)` al arrancar | Falta `AddInfrastructure(...)`: Application pide la interfaz y nadie registró la implementación. | `builder.Services.AddInfrastructure(builder.Configuration);` en `Program.cs`. |
| `SQLite Error 1: 'no such table: Cuentas'.` | No hay migraciones (o no se copió `Datos/Migraciones`) y `MigrateAsync` no tiene nada que aplicar. | Crear la migración (paso 6) y volver a arrancar. |
| `error CS0234: The type or namespace name 'EntityFrameworkCore' does not exist in the namespace 'Microsoft' (are you missing an assembly reference?)` en Domain | Se quiso poner `[Index]`, `[Precision]` u otro atributo de EF Core en la entidad. | Va en `Infrastructure/Datos/Configuraciones` con Fluent API. No le agregues el paquete a Domain. |
| `error MSB4006: There is a circular dependency in the target dependency graph involving target "_GenerateRestoreProjectPathWalk".` | Application referencia a Infrastructure (por ejemplo, para usar el `DbContext` en el servicio), e Infrastructure ya referencia a Application. | Quitar la referencia. Lo que el servicio necesite de la base va en una interfaz de Application (`ICuentaRepository`). |
| `Expected dependencias to contain only items matching t.Namespace.StartsWith("Cuentas.Application") because un controller no recibe el DbContext ni un repositorio: llama a un caso de uso, but {Cuentas.Infrastructure.Datos.AppDbContext} do(es) not match.` | Un controller recibe el `DbContext`. Compila, porque Api referencia a Infrastructure, pero rompe la regla. | Mover la lógica a un caso de uso de Application y la consulta al repositorio. |
| `No backing field was found for property 'Cuenta.Movimientos'. Name the backing field so that it is discovered by convention, configure the backing field to use, or use a different 'PropertyAccessMode'.` | Se renombró la lista privada `_movimientos` y la configuración pide `PropertyAccessMode.Field`. | `.HasField("_nombreNuevo")`, o volver al nombre `_` + la propiedad en camelCase. |
| `Cannot resolve scoped service 'Cuentas.Infrastructure.Datos.AppDbContext' from root provider.` | Pedir el `DbContext` a `app.Services` sin un scope, por ejemplo para migrar al arrancar. | `using var scope = app.Services.CreateScope();`, como en `InicializadorBaseDeDatos.cs`. |
| 400 con `"$.tipo": ["The JSON value could not be converted to Cuentas.Application.Cuentas.AbrirCuentaDto. Path: $.tipo ..."]` | El tipo llegó como un texto que no existe (`"Plazo"`). Lo rechaza `[ApiController]` antes del validador. | Mandar `"Ahorro"` o `"Corriente"`. Un número que no existe (`5`) sí llega y lo para `IsInEnum`: `'Tipo' tiene un rango de valores que no incluye '5'.` |
| 400 en inglés `"The Titular field is required."` cuando falta el titular | Sin `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`, `[ApiController]` revisa los `string` no anulables antes que FluentValidation. | La opción en `AddControllers` (ya está). Así sale `'Titular' no debería estar vacío.` |

## Cómo lo explico al evaluador
- Separé la API en cuatro proyectos con las referencias hacia adentro: Domain no depende de nadie, Application solo de Domain, Infrastructure implementa lo que Application pide y Api une todo en `Program.cs`.
- Las reglas del negocio, como el depósito mínimo y el saldo nunca negativo, viven en la entidad `Cuenta` con setters privados: no hay forma de dejar una cuenta inválida, y se prueban sin base ni mocks.
- Application define `ICuentaRepository` e Infrastructure lo implementa con EF Core. Es inversión de dependencias: pruebo los casos de uso con Moq y puedo cambiar SQLite por SQL Server sin tocar las reglas. Un test de arquitectura falla si alguien rompe la regla.
- No siempre vale la pena: en un CRUD chico es sobreingeniería. Conviene cuando el sistema va a crecer y las reglas importan, como en un banco.

## Comandos
```bash
cd 23-clean-architecture
dotnet run --project src/Cuentas.Api     # abre http://localhost:5230/swagger (crea src/Cuentas.Api/cuentas-clean.db con 3 cuentas)
dotnet test                              # 27 tests

# Migraciones: viven en Infrastructure, pero el proyecto de inicio es Api
dotnet tool install --global dotnet-ef --version 8.0.34    # una sola vez por máquina
dotnet ef migrations add NombreDelCambio --project src/Cuentas.Infrastructure --startup-project src/Cuentas.Api --output-dir Datos/Migraciones
dotnet ef database update --project src/Cuentas.Infrastructure --startup-project src/Cuentas.Api   # opcional: la app ya migra al arrancar

curl "http://localhost:5230/api/cuentas?titular=ana"
curl http://localhost:5230/api/cuentas/1
curl -X POST http://localhost:5230/api/cuentas -H "Content-Type: application/json" -d "{\"titular\":\"Pedro Almonte\",\"tipo\":\"Corriente\",\"depositoInicial\":1500}"
curl -X POST http://localhost:5230/api/cuentas/3/retiros -H "Content-Type: application/json" -d "{\"monto\":5000}"   # 422
```
