# 02 - Arreglar una API con errores

## Enunciado
> Te entregan una API de cuentas bancarias (.NET 8, EF Core, SQLite). En la demo "funciona", pero en producción se cae con carga, se pone lenta y muestra saldos equivocados.
> - Encuentra y corrige los errores sin reescribir la API desde cero.
> - Revisa concurrencia sobre el saldo, rendimiento de las consultas, seguridad del SQL, manejo de errores, códigos HTTP, ciclos de vida en la inyección de dependencias y lectura de la configuración.
> - Para cada error explica el síntoma, cómo lo encontraste y cómo lo corregiste.
> - Agrega pruebas que demuestren las correcciones más importantes.
> - La API consulta la tasa del dólar a un servicio HTTP externo (aquí simulado dentro de la misma API, en `api/tasas-falsas/usd`).

`antes/` es la API con los 11 errores, tal como la daría el evaluador (sin pistas en los comentarios). `despues/` es la misma API corregida, con los mismos nombres de archivo para compararlas lado a lado, y cada arreglo marcado con `// OJO (error N)`, numerado igual que la tabla de abajo. Copia siempre de `despues/`.

## Copiar y pegar en 7 pasos
1. Compila la API que te den (`dotnet build`) y anota los warnings: CS8602 (posible null), CS4014 (falta un `await`), EF1002 (SQL interpolado en `FromSqlRaw`). Ya son pistas. OJO: el compilador no lo ve todo; en `antes/` solo sale CS8602, porque el SQL se arma concatenado en una variable (EF1002 solo marca el interpolado dentro de la llamada) y un `async void` nunca da CS4014. El resto sale con Ctrl+F (paso 5).
2. En `appsettings.json`, dentro de `Logging:LogLevel`, agrega `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` y llama cada endpoint una vez desde Swagger: en la consola verás el SQL (N+1, inyección) y las excepciones.
3. En `Program.cs` copia los PASO 2, 3 y 4 de [despues/CuentasApi/Program.cs](despues/CuentasApi/Program.cs): `AddDbContext` (Scoped) con sus servicios en `AddScoped`, `AddOptions<TasaCambioOptions>()...ValidateOnStart()` y `AddHttpClient<ITasaCambioService, TasaCambioService>(...)`.
4. Copia `TasaCambioOptions` y `TasaCambioService` de [despues/CuentasApi/Services/TasaCambioService.cs](despues/CuentasApi/Services/TasaCambioService.cs) y la sección `"TasaCambio"` de [despues/CuentasApi/appsettings.json](despues/CuentasApi/appsettings.json); cambia la URL base y la ruta del servicio real.
5. En el controlador aplica cada corrección de la tabla de errores (Ctrl+F `OJO (error` en [despues/CuentasApi/Controllers/CuentasController.cs](despues/CuentasApi/Controllers/CuentasController.cs)): `Select` al DTO, `FromSql`, `null` → `NotFound()`, `ExecuteUpdateAsync` con `Saldo >= monto` dentro de una transacción, `async`/`await` y códigos 400/404/409/503.
6. Para los tests copia la carpeta [despues/CuentasApi.Tests/](despues/CuentasApi.Tests/), cambia `AppDbContext`, `ITasaCambioService`, `TasaCambioService` y el namespace por los tuyos, y agrega `public partial class Program { }` al final de `Program.cs`.
7. Corre `dotnet build` y `dotnet test` desde la carpeta de la solución (`despues/`).

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [antes/CuentasApi/](antes/CuentasApi/) | La API con los 11 errores, para practicar encontrarlos. | Nada: no copies de aquí. |
| [despues/CuentasApi/Program.cs](despues/CuentasApi/Program.cs) | Registros correctos: DbContext Scoped, opciones validadas al arrancar, cliente HTTP tipado, `EnsureCreated`. | Cadena de conexión, sección de opciones, interfaz y clase del cliente tipado. |
| [despues/CuentasApi/Controllers/CuentasController.cs](despues/CuentasApi/Controllers/CuentasController.cs) | Endpoints corregidos: listado sin N+1, búsqueda parametrizada, depósito y retiro atómicos, códigos HTTP correctos, saldo en dólares async. | Entidad, rutas y la condición del `ExecuteUpdateAsync` (`Saldo >= monto`). |
| [despues/CuentasApi/Services/TasaCambioService.cs](despues/CuentasApi/Services/TasaCambioService.cs) | `TasaCambioOptions` con `[Required, Url]` y el cliente tipado que pide la tasa del dólar. | Nombre de la sección, propiedades de las opciones y ruta del servicio real. |
| [despues/CuentasApi/Services/AuditoriaService.cs](despues/CuentasApi/Services/AuditoriaService.cs) | Auditoría con `async Task` que el controlador sí espera. | Campos que guardas en la auditoría. |
| [despues/CuentasApi/Data/AppDbContext.cs](despues/CuentasApi/Data/AppDbContext.cs) | DbSets, `HasPrecision(18, 2)` para el dinero y datos semilla con `HasData`. | Tus DbSet, configuraciones y datos semilla. |
| [despues/CuentasApi/Models/Entidades.cs](despues/CuentasApi/Models/Entidades.cs) | Cliente, Cuenta, Transaccion y Auditoria (no cambiaron entre antes y despues). | Tus entidades. |
| [despues/CuentasApi/Dtos/CuentaDtos.cs](despues/CuentasApi/Dtos/CuentaDtos.cs) | Records de entrada y salida. | Campos que expone tu API. |
| [despues/CuentasApi/Controllers/TasasFalsasController.cs](despues/CuentasApi/Controllers/TasasFalsasController.cs) | Servicio de tasas falso dentro de la misma API, para correr sin internet. | Bórralo cuando tengas la URL real. |
| [despues/CuentasApi.Tests/CuentasApiFactory.cs](despues/CuentasApi.Tests/CuentasApiFactory.cs) | `WebApplicationFactory` con SQLite en memoria (`Cache=Shared`) y el cliente de tasas apuntando al TestServer. | Nombre del DbContext y del cliente tipado. |
| [despues/CuentasApi.Tests/ContadorDeConsultas.cs](despues/CuentasApi.Tests/ContadorDeConsultas.cs) | `DbCommandInterceptor` que cuenta las consultas (test de N+1). | Nada. |
| [despues/CuentasApi.Tests/CuentasControllerTests.cs](despues/CuentasApi.Tests/CuentasControllerTests.cs) | Tests de los errores 1, 4, 5, 6 y 7. | Rutas y datos semilla esperados. |
| [despues/CuentasApi.Tests/ConcurrenciaTests.cs](despues/CuentasApi.Tests/ConcurrenciaTests.cs) | Test del error 9: 10 retiros y 10 depósitos en paralelo. | Montos y cantidad de peticiones. |
| [despues/CuentasApi.Tests/TasaCambioTests.cs](despues/CuentasApi.Tests/TasaCambioTests.cs) | Tests de los errores 3, 8, 10 y 11 (tasa real, 503 y arranque con configuración mala). | Clave de configuración y tasa esperada. |

## Errores encontrados y cómo los corregí
| # | Error | Síntoma | Cómo lo encontré | Cómo lo corregí | Dónde (archivo y método) |
|---|---|---|---|---|---|
| 1 | `async void` en la auditoría ("fire and forget"). | La respuesta sale antes de guardar la auditoría; si la auditoría falla, ningún `try/catch` atrapa la excepción y se cae el proceso; con carga usa el DbContext en paralelo con el controlador. | Ctrl+F `async void`. El compilador no avisa (sí avisa CS4014 cuando falta el `await` de un `Task`). | `Task RegistrarAsync(...)` y `await` en el controlador, dentro de la transacción del movimiento. Test: la auditoría ya existe cuando llega la respuesta. | `Services/AuditoriaService.cs` → `RegistrarAsync`; `Controllers/CuentasController.cs` → `Depositar`, `Retirar` |
| 2 | `AppDbContext` registrado como Singleton (y `AuditoriaService` también). | Con peticiones a la vez: `A second operation was started on this context instance before a previous operation completed`; datos viejos (el change tracker nunca se limpia) y memoria que crece. | Revisando los registros de `Program.cs`: `ServiceLifetime.Singleton` en `AddDbContext`. | `AddDbContext` sin ese parámetro (Scoped, uno por petición) y `AddScoped` para los servicios que reciben el DbContext. | `Program.cs` → PASO 2 |
| 3 | `new HttpClient()` en cada llamada. | Con carga se agotan los puertos (sockets en `TIME_WAIT`): `SocketException: Only one usage of each socket address (protocol/network address/port) is normally permitted`. | Ctrl+F `new HttpClient`. | Cliente tipado con `AddHttpClient<ITasaCambioService, TasaCambioService>`; el `HttpClient` llega por constructor y IHttpClientFactory reutiliza los handlers. | `Program.cs` → PASO 4; `Services/TasaCambioService.cs` → constructor |
| 4 | N+1 en el listado: un SELECT de cuentas y luego 2 consultas por cada cuenta. | `GET /api/cuentas` manda 9 consultas con las 4 cuentas semilla (1 + 2 por cuenta); con 1000 cuentas serían 2001. | Log de EF en Information: el mismo SELECT se repite con otro parámetro. | Un solo `Select` al DTO con el titular y las 3 últimas transacciones: EF manda 1 consulta (JOIN + `ROW_NUMBER`). Test que cuenta comandos con un `DbCommandInterceptor`. | `Controllers/CuentasController.cs` → `Listar` |
| 5 | SQL concatenado en `FromSqlRaw` (inyección SQL). | `GET /api/cuentas/buscar?titular=x' OR 1=1 --` devuelve las 4 cuentas de los 3 clientes. | Ctrl+F `FromSqlRaw` y `ExecuteSqlRaw` con `+` o `$"..."` (con `$"..."` EF Core avisa EF1002; con `+` no avisa nada). | `FromSql($"... LIKE {patron}")`: EF convierte cada `{}` en un parámetro. Test: el ataque devuelve una lista vacía. | `Controllers/CuentasController.cs` → `Buscar` |
| 6 | `FirstOrDefault` sin validar `null`. | `GET /api/cuentas/999` responde 500 con `NullReferenceException` en vez de 404. | Warning CS8602 al compilar y el stack trace en la consola. | `if (cuenta is null) return NotFound();` antes de usarla. | `Controllers/CuentasController.cs` → `ObtenerPorId` |
| 7 | Códigos HTTP incorrectos. | Monto 0 y saldo insuficiente responden 200 OK con `{"error": ...}` (quien llama lo toma como éxito); depositar en una cuenta que no existe responde 400. | Probando los casos de error en Swagger y mirando el código, no solo el body. | 400 monto inválido, 404 cuenta no existe, 409 saldo insuficiente, 503 servicio de tasas caído, todos con `ProblemDetails`. | `Controllers/CuentasController.cs` → `Depositar`, `Retirar`, `SaldoEnDolares` |
| 8 | `catch { }` vacío en el servicio de tasas. | `GET /api/cuentas/1/saldo-usd` responde 200 con `tasaUsd: 0` y `saldoUsd: 0`, sin nada en el log. | Ctrl+F `catch`; al quitar el catch salió `An invalid request URI was provided...` (la causa real era el error 10). | Sin catch en el servicio; en el controlador solo `HttpRequestException` y `TaskCanceledException`, con `LogError` y 503. | `Services/TasaCambioService.cs` → `ObtenerTasaUsdAsync`; `Controllers/CuentasController.cs` → `SaldoEnDolares` |
| 9 | Condición de carrera al actualizar el saldo (leer, restar en C#, guardar). | Retiros simultáneos leen el mismo saldo y todos pasan la validación: con ese patrón, 10 retiros de 30 sobre un saldo de 100 respondieron los 10 OK (debían pasar 3). Se pierde dinero o el saldo queda negativo. | Leyendo `if (cuenta.Saldo < monto) ... cuenta.Saldo -= monto; SaveChanges()`; lo confirmé con el test de 10 retiros en paralelo. | `ExecuteUpdateAsync` con `WHERE Id = @id AND Saldo >= @monto` (la BD valida y descuenta en un paso) dentro de una transacción con el movimiento y la auditoría; 0 filas → 404 o 409. | `Controllers/CuentasController.cs` → `Depositar`, `Retirar` |
| 10 | Configuración mal leída y sin validar: `configuration["TasaCambio:Url"]` cuando la clave es `UrlBase`. | La URL llega `null`, la app arranca sin quejarse y falla en la primera llamada (y el catch vacío lo esconde). | Comparando las claves que lee el código con `appsettings.json` después de ver la excepción del error 8. | Options pattern: `TasaCambioOptions` con `[Required, Url]` + `ValidateDataAnnotations().ValidateOnStart()`. Si falta, la app no arranca y dice qué clave es. | `Services/TasaCambioService.cs` → `TasaCambioOptions`; `Program.cs` → PASO 3 |
| 11 | Endpoint que bloquea con `.Result`. | Cada petición bloquea un hilo del pool mientras espera la red; con carga se agota el thread pool y todo se pone lento (en ASP.NET clásico o WinForms, deadlock). Las excepciones llegan envueltas en `AggregateException`. | Ctrl+F `.Result`, `.Wait()` y `GetAwaiter().GetResult()`. | Acción `async Task<ActionResult<...>>` con `await` de punta a punta y `CancellationToken`. | `Controllers/CuentasController.cs` → `SaldoEnDolares` |

Por qué UPDATE atómico y no token de concurrencia (error 9): con `WHERE Saldo >= monto` la base de datos valida y descuenta en una sola instrucción, no hay que reintentar ni manejar `DbUpdateConcurrencyException`, y funciona igual en SQL Server. El token (`[Timestamp] public byte[] RowVersion`) conviene cuando el usuario edita varias columnas de un registro y hay que detectar que otro lo cambió mientras tanto.

### Cómo buscar estos errores en código ajeno
- Compila y lee los warnings: CS4014 (llamada async sin `await`), CS1998 (método `async` sin ningún `await`), CS8602/CS8604 (posible null), EF1002 (SQL interpolado en `FromSqlRaw`/`ExecuteSqlRaw`).
- Activa el log del SQL de EF y llama cada endpoint una vez: si el mismo SELECT se repite con otro parámetro, es N+1; si ves el texto del usuario pegado dentro del SQL (en vez de `@p0`), es inyección.
- Revisa `Program.cs` antes que nada: `ServiceLifetime.Singleton` en `AddDbContext`, `AddSingleton` de servicios que reciben el DbContext, falta de `AddHttpClient` y `Configuration["..."]` sin validar.
- Ctrl+F: `async void`, `.Result`, `.Wait()`, `GetAwaiter().GetResult()`, `new HttpClient`, `catch {`, `catch (Exception) {`, `FromSqlRaw`, `ExecuteSqlRaw`.
- Busca leer-modificar-guardar sobre saldos o inventarios (`cuenta.Saldo -= ...` y después `SaveChanges`): sin UPDATE atómico, token de concurrencia o bloqueo, es una condición de carrera.
- Prueba los casos de error en Swagger y mira el código HTTP: un 200 con `{ error }` o un 500 por un id que no existe son errores.
- Compara cada clave que lee el código con `appsettings.json` (mayúsculas, `:` entre secciones, `__` en variables de entorno).

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `InvalidOperationException: A second operation was started on this context instance before a previous operation completed.` | El mismo DbContext lo usan dos hilos a la vez: registrado como Singleton, capturado en un Singleton o una llamada async sin `await`. | `AddDbContext` (Scoped), servicios que lo usan en `AddScoped` y `await` en cada llamada. |
| `Cannot consume scoped service 'CuentasApi.Data.AppDbContext' from singleton 'CuentasApi.Services.IAuditoriaService'.` | Pasaste el DbContext a Scoped pero el servicio que lo recibe sigue como Singleton. | Registra el servicio con `AddScoped`. |
| `Unable to resolve service for type 'System.Net.Http.HttpClient' while attempting to activate 'CuentasApi.Services.TasaCambioService'.` | El servicio pide `HttpClient` por constructor pero se registró con `AddScoped`. | Regístralo con `AddHttpClient<ITasaCambioService, TasaCambioService>(...)` y quita el `AddScoped`. |
| `OptionsValidationException: DataAnnotation validation failed for 'TasaCambioOptions' members: 'UrlBase' with the error: 'The UrlBase field is required.'.` | Falta la sección `TasaCambio` o la clave `UrlBase` en `appsettings.json` (o está mal escrita). | Corrige la clave: es justo lo que `ValidateOnStart` debe atrapar al arrancar. |
| `InvalidOperationException: An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.` | La URL base llegó null o vacía y la ruta es relativa. | Opciones validadas y `BaseAddress` del cliente tipado terminada en `/`. |
| `The configured execution strategy 'SqlServerRetryingExecutionStrategy' does not support user-initiated transactions. Use the execution strategy returned by 'DbContext.Database.CreateExecutionStrategy()' to execute all the operations in the transaction as a retriable unit.` | `BeginTransactionAsync` con SQL Server y `EnableRetryOnFailure`. | Envuelve la transacción en `await _db.Database.CreateExecutionStrategy().ExecuteAsync(async () => { ... })`. |
| `SQLite does not support expressions of type 'decimal' in ORDER BY clauses. Convert the values to a supported type, or use LINQ to Objects to order the results on the client side.` | `OrderBy(c => c.Saldo)` con SQLite (guarda el decimal como texto). | Ordena por otra columna o en memoria después del `ToListAsync`; en SQL Server no pasa. |
| `SQLite Error 1: 'no such table: Cuentas'.` | En los tests se cerró la última conexión de la BD en memoria o no corrió `EnsureCreated`. | Mantén abierta `_conexionViva` en `CuentasApiFactory` y deja el `EnsureCreated` de `Program.cs`. |

## Cómo lo explico al evaluador
- Primero compilé, leí los warnings y activé el log del SQL de EF: así salieron el null (CS8602), el N+1 y la inyección sin leer todo el código.
- Revisé `Program.cs` antes que los controladores porque ahí están los errores de ciclo de vida: el DbContext va Scoped, el HttpClient sale de IHttpClientFactory y la configuración se valida al arrancar para que falle temprano y no en producción.
- Para el saldo usé un UPDATE atómico con `Saldo >= monto` en el WHERE, dentro de una transacción: la base de datos valida y descuenta en un solo paso, así dos retiros a la vez no dejan el saldo negativo.
- Corregí con el cambio mínimo (mismos archivos, mismas rutas) y dejé un test por cada error importante, para demostrar el arreglo y que no vuelva.

## Comandos
```bash
# Versión corregida (despues), puerto 5021
cd despues
dotnet restore
dotnet build                        # 0 errores, 0 warnings
dotnet test                         # 16 tests en verde
dotnet test --filter "FullyQualifiedName~ConcurrenciaTests"   # solo los de concurrencia
dotnet run --project CuentasApi     # Swagger: http://localhost:5021/swagger

# Versión con errores (antes), puerto 5020
cd ../antes
dotnet build                        # 0 errores, 1 warning CS8602 (es una de las pistas)
dotnet run --project CuentasApi     # Swagger: http://localhost:5020/swagger

# Comparar la inyección con las dos APIs corriendo
curl "http://localhost:5020/api/cuentas/buscar?titular=x%27%20OR%201%3D1%20--"   # antes: las 4 cuentas
curl "http://localhost:5021/api/cuentas/buscar?titular=x%27%20OR%201%3D1%20--"   # despues: []

# Volver a los datos semilla: borra la BD que se crea al arrancar (dentro de CuentasApi/)
rm CuentasApi/cuentas.db*
```
