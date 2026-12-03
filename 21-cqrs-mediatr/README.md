# 21 - CQRS con MediatR

## Enunciado
> La API de cuentas con CQRS y MediatR: Commands y Queries, Handlers, pipeline behaviors de validación y logging. Cuándo vale la pena y cuándo es sobreingeniería.

API en el puerto 5210 con 5 casos de uso (3 Commands y 2 Queries), un archivo por caso de uso, y dos behaviors que envuelven a todos. 35 tests.

| Caso de uso | Tipo | Endpoint | Respuestas |
|---|---|---|---|
| `AbrirCuenta` | Command | `POST api/cuentas` | 201 con `Location`, o 400 |
| `Depositar` | Command | `POST api/cuentas/{id}/depositos` | 200 con el saldo nuevo, 400 o 404 |
| `Retirar` | Command | `POST api/cuentas/{id}/retiros` | 200, 400, 404 o 422 (saldo insuficiente) |
| `ObtenerCuenta` | Query | `GET api/cuentas/{id}` | Detalle con los últimos 10 movimientos, o 404 |
| `ListarCuentas` | Query | `GET api/cuentas?titular=&pagina=&tamanoPagina=` | Una página con el total, o 400 |

### Cómo viaja una petición
```text
POST /api/cuentas/3/retiros   { "monto": 5000 }
  CuentasController     arma RetirarCommand(3, 5000, null) y llama a mediator.Send(...)
  LoggingBehavior       arranca el cronómetro
  ValidationBehavior    corre RetirarValidator (formato). Si falla: ValidationException -> 400
  RetirarHandler        busca la cuenta (404), revisa el saldo (422), resta y guarda
  LoggingBehavior       "Command RetirarCommand rechazado en 12 ms: Saldo insuficiente en la cuenta 1000000003..."
  ManejadorErrores      ReglaDeNegocioException -> 422 con ProblemDetails y traceId
```

### Command o Query
| | Command | Query |
|---|---|---|
| Qué hace | Cambia el estado: abrir, depositar, retirar. | Solo lee. |
| En la base | Carga la entidad, la cambia y hace `SaveChanges`. | `Select` directo al DTO. Nunca `SaveChanges`. |
| Qué devuelve | Lo mínimo: el id o el estado nuevo. | La forma exacta que pide la pantalla (`CuentaDetalleDto` no es una tabla). |
| Nombre | Un verbo: `RetirarCommand`. | Lo que se pide: `ObtenerCuentaQuery`. |
| Marca | `ICommand<T>` | `IQuery<T>` |

### Dónde va cada validación
| Qué se revisa | Dónde | Por qué | Respuesta |
|---|---|---|---|
| Formato: obligatorio, largo, rango, decimales, enum | Validador (FluentValidation) | Solo mira los datos que llegaron, y corre antes del handler. | 400 con un error por campo |
| Que la cuenta exista | Handler | Lo sabe la base. | 404 |
| Que alcance el saldo | Handler (en el proyecto 24, dentro de la entidad) | Depende del estado actual de la cuenta. | 422 |
| Número de cuenta único | Base (índice único) | Es lo único que lo garantiza con peticiones simultáneas. | 500, o 409 si se atrapa |

### Cuándo vale la pena y cuándo es sobreingeniería
| Vale la pena | Es sobreingeniería |
|---|---|
| Muchos casos de uso con reglas transversales (validación, log, auditoría, transacción) que se repetirían en cada servicio. | Un CRUD de cuatro endpoints sin reglas: un servicio, o el `DbContext` en el controller, alcanza. |
| Varios desarrolladores en paralelo: un archivo por caso de uso, menos conflictos de merge. | Una app pequeña de una o dos personas: más archivos que leer para hacer lo mismo. |
| Lecturas y escrituras con necesidades distintas: consultas pesadas con Dapper o vistas, escrituras con EF y reglas. | Convertir "CQRS" en dos bases separadas, eventos y consistencia eventual sin que haga falta: eso es otro nivel y casi nunca se necesita. |
| Probar cada caso de uso por separado. | Cuando MediatR solo esconde una llamada: "Ir a la definición" del IDE ya no lleva al handler. |

CQRS no obliga a usar MediatR: es separar los comandos de las consultas. MediatR solo resuelve quién atiende cada request y arma el pipeline.

### Lo mismo sin MediatR
```csharp
// El handler es una clase normal registrada en DI.
builder.Services.AddScoped<RetirarHandler>();

[HttpPost("{id:int}/retiros")]
public async Task<CuentaDto> Retirar(int id, OperacionRequest cuerpo,
    [FromServices] IValidator<RetirarCommand> validador, [FromServices] RetirarHandler handler, CancellationToken ct)
{
    var comando = new RetirarCommand(id, cuerpo.Monto, cuerpo.Descripcion);
    await validador.ValidateAndThrowAsync(comando, ct);   // lo que hacía el ValidationBehavior
    return await handler.Handle(comando, ct);
}
```
Sin pipeline, la validación y el log se llaman a mano en cada endpoint, o con un decorador.

### MediatR y su licencia
- MediatR 12.5.0 es la última versión con licencia Apache 2.0. Desde la 13.0 pide una clave de licencia comercial, por eso aquí la versión va fija en 12.5.0.
- En la 12.5 el delegado `next` de los behaviors recibe el `CancellationToken`: `next(cancellationToken)`. En un test se escribe `_ => ...`.

## Copiar y pegar en 6 pasos
1. `dotnet new webapi -n Cuentas.Api -f net8.0 --use-controllers`.
2. Paquetes: `dotnet add package MediatR --version 12.5.0`, `dotnet add package FluentValidation.DependencyInjectionExtensions --version 11.12.0` (trae FluentValidation) y `dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.34` (o `SqlServer`).
3. Copia [Comun/](src/Cuentas.Api/Comun): las marcas `ICommand`/`IQuery` y las excepciones, los dos behaviors y `ManejadorErrores`.
4. Un archivo por caso de uso en la carpeta del módulo, con el Command o la Query, su validador y su handler. [AbrirCuenta.cs](src/Cuentas.Api/Cuentas/AbrirCuenta.cs) sirve de plantilla.
5. En `Program.cs`, los `PASO 1` a `PASO 3` (los behaviors en ese orden) y `app.UseExceptionHandler()`. En `appsettings.json`, la línea de `ExceptionHandlerMiddleware`.
6. El controller recibe `ISender` y solo hace `Send`.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [Comun/Mensajes.cs](src/Cuentas.Api/Comun/Mensajes.cs) | `ICommand<T>` e `IQuery<T>` (marcan la intención) y las excepciones `NoEncontradoException` (404) y `ReglaDeNegocioException` (422). | Nada. |
| [Comun/LoggingBehavior.cs](src/Cuentas.Api/Comun/LoggingBehavior.cs) | Registra cada request: cuánto tardó, si fue rechazado y por qué, o si falló con su excepción. | `MilisegundosLento`. |
| [Comun/ValidationBehavior.cs](src/Cuentas.Api/Comun/ValidationBehavior.cs) | Corre los validadores del request antes del handler y lanza `ValidationException` con todos los errores. | Nada. |
| [Comun/ManejadorErrores.cs](src/Cuentas.Api/Comun/ManejadorErrores.cs) | `IExceptionHandler`: cada excepción a su ProblemDetails (400, 404, 422, 500). | Tus excepciones y códigos. |
| [Cuentas/AbrirCuenta.cs](src/Cuentas.Api/Cuentas/AbrirCuenta.cs) | Command + validador con una regla condicional (`When`) + handler que genera el número y guarda el depósito. | Las reglas y el mínimo de la corriente. |
| [Cuentas/Depositar.cs](src/Cuentas.Api/Cuentas/Depositar.cs) y [Retirar.cs](src/Cuentas.Api/Cuentas/Retirar.cs) | Commands con 404 y la regla del saldo (422). | Las reglas. |
| [Cuentas/ObtenerCuenta.cs](src/Cuentas.Api/Cuentas/ObtenerCuenta.cs) y [ListarCuentas.cs](src/Cuentas.Api/Cuentas/ListarCuentas.cs) | Queries con `Select` directo al DTO, filtro con `LIKE` y paginación validada. | Los campos del DTO y el tamaño máximo de página. |
| [Cuentas/CuentaDtos.cs](src/Cuentas.Api/Cuentas/CuentaDtos.cs) | Los DTOs de respuesta, con mapeo a mano. | Tus campos. |
| [Controllers/CuentasController.cs](src/Cuentas.Api/Controllers/CuentasController.cs) | Arma el request y llama a `Send`. | Rutas. |
| [Program.cs](src/Cuentas.Api/Program.cs) | `AddMediatR` con los behaviors, `AddValidatorsFromAssemblyContaining`, ProblemDetails con `traceId`. | El proveedor de base. |
| [Cuentas.Api.http](src/Cuentas.Api/Cuentas.Api.http) | Pedidos de prueba en orden, incluidos los que fallan. | Nada. |
| [tests/Cuentas.Tests](tests/Cuentas.Tests) | Handlers solos (10), validadores con `TestValidate` (12), el pipeline sin HTTP (4) y la API completa (8). | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `ArgumentException: No assemblies found to scan. Supply at least one assembly to scan for handlers.` al arrancar | `AddMediatR` sin decirle dónde buscar los handlers. | `cfg.RegisterServicesFromAssemblyContaining<Program>()`. |
| `InvalidOperationException: No service for type 'MediatR.IRequestHandler`2[Cuentas.Api.Cuentas.RetirarCommand,Cuentas.Api.Cuentas.CuentaDto]' has been registered.` | El handler está en otro proyecto que no se escanea, o sus tipos no coinciden con los del request (`IRequestHandler<RetirarCommand, OtraCosa>`). | Escanear ese proyecto con `RegisterServicesFromAssemblyContaining<UnTipoDeAhi>()` y revisar los tipos. |
| `Unable to resolve service for type 'MediatR.ISender' while attempting to activate 'Cuentas.Api.Controllers.CuentasController'.` | Falta `AddMediatR`. | Agregarlo (`PASO 1` de `Program.cs`). |
| Todo pasa sin validar y no hay ningún error | Falta `AddValidatorsFromAssemblyContaining<Program>()`, o los validadores están en otro proyecto. | Registrarlos desde el proyecto donde están. |
| Un dato inválido devuelve 500 con `FluentValidation.ValidationException: Validation failed:` | Falta `AddExceptionHandler<ManejadorErrores>()` o `app.UseExceptionHandler()`. | Los dos, más `AddProblemDetails()`. |
| Mensajes en inglés: `'Titular' must not be empty.` | FluentValidation usa la cultura del servidor. | `ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es")`, o `WithMessage` en cada regla. |
| 400 con `"$.tipo": ["The JSON value could not be converted to Cuentas.Api.Cuentas.AbrirCuentaCommand. Path: $.tipo ..."]` | El tipo llegó como un texto que no existe (`"Plazo"`). Lo rechaza `[ApiController]` antes de llegar a MediatR. | Mandar `"Ahorro"` o `"Corriente"`. Un número que no existe (`5`) sí llega y lo para `IsInEnum`. |
| 400 en inglés `"The Titular field is required."` cuando falta el titular (y además `"comando": ["The comando field is required."]` con el tipo `"Plazo"`) | Sin `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`, `[ApiController]` revisa los `string` no anulables antes que MediatR y FluentValidation. | La opción en `AddControllers` (ya está). Así sale `'Titular' no debería estar vacío.` |
| Cada 400, 404 o 422 deja en el log un `fail: Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware[1]` con stack trace | En .NET 8 el middleware registra toda excepción, aunque un `IExceptionHandler` la maneje. | `"Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware": "None"` en `appsettings.json` (ya está). Los 500 los registra `ManejadorErrores` con la excepción. |
| `error CS1593: Delegate 'RequestHandlerDelegate<CuentaDetalleDto>' does not take 0 arguments` en un test | En MediatR 12.5 el delegado `next` recibe el `CancellationToken`. | `_ => ...` en vez de `() => ...`. |
| `A second operation was started on this context instance before a previous operation completed.` | Los validadores corren con `Task.WhenAll` y dos consultan el mismo `DbContext` a la vez. | Correrlos uno por uno, como `ValidationBehavior`. |
| El log no muestra las peticiones rechazadas por validación | `ValidationBehavior` está registrado antes que `LoggingBehavior`. | El primero que se registra envuelve a los demás: `LoggingBehavior` primero. |
| El Command responde 200 pero el cambio no queda guardado | Falta `SaveChangesAsync` en el handler. | Un `SaveChangesAsync` al final de cada Command. |

## Cómo lo explico al evaluador
- Separé escrituras de lecturas. Los Commands cargan la entidad, aplican la regla y guardan; las Queries hacen `Select` directo al DTO que pide la pantalla. Cada caso de uso es un archivo con su request, su validador y su handler.
- El controller solo manda el request con MediatR. Lo transversal va en pipeline behaviors: uno registra cuánto tardó cada request y por qué se rechazó, y otro corre FluentValidation antes del handler, así ningún handler recibe datos mal formados.
- El formato se valida en el validador (400). Lo que depende de la base, como si existe la cuenta o si alcanza el saldo, va en el handler (404 y 422). Un `IExceptionHandler` convierte todo en ProblemDetails con `traceId`.
- No siempre vale la pena: en un CRUD chico es más código para lo mismo, y conviene cuando hay muchos casos de uso con reglas comunes. CQRS tampoco obliga a usar MediatR ni dos bases de datos. Uso la 12.5.0 porque desde la 13 la licencia es comercial.

## Comandos
```bash
cd 21-cqrs-mediatr
dotnet run --project src/Cuentas.Api     # abre http://localhost:5210/swagger
dotnet test                              # 35 tests

curl "http://localhost:5210/api/cuentas?titular=ana"
curl http://localhost:5210/api/cuentas/1
curl -X POST http://localhost:5210/api/cuentas -H "Content-Type: application/json" -d "{\"titular\":\"Pedro Almonte\",\"tipo\":\"Ahorro\",\"depositoInicial\":1500}"
curl -X POST http://localhost:5210/api/cuentas/3/retiros -H "Content-Type: application/json" -d "{\"monto\":5000}"   # 422
```
