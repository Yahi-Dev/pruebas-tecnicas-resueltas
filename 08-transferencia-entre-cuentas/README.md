# 08 - Transferencia entre cuentas

## Enunciado
> Crea un endpoint que transfiera dinero de una cuenta a otra. Tiene que ser todo o nada (transacción de base de datos), rechazar saldo insuficiente, cuenta inexistente y monto negativo, controlar la concurrencia con RowVersion para que dos operaciones a la vez no dejen un saldo mal calculado, y llevar tests.

API en `http://localhost:5080` (Swagger en `/swagger`). Usa SQLite por defecto (no hay que instalar nada) y pasa a SQL Server LocalDB cambiando una línea del `appsettings.json`.

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/cuentas` | Cuentas con su saldo. Semilla: 1 = 10,000 / 2 = 5,000 / 3 = 0. |
| GET | `/api/cuentas/{id}` | Saldo y últimos 20 movimientos (404 si no existe). |
| POST | `/api/transferencias` | 200 con el comprobante, o 400 / 404 / 409 / 422 con ProblemDetails. |

Por qué cada código:
- **400**: la petición está mal (monto cero o negativo, más de 2 decimales, misma cuenta, descripción de más de 200). Se corrige y se vuelve a mandar.
- **404**: la cuenta origen o destino no existe.
- **422**: la petición está bien formada, pero la regla de negocio no la deja pasar (saldo insuficiente).
- **409**: otra operación cambió la cuenta entre la lectura y el guardado (RowVersion distinto). No se tocó nada; se puede reintentar.

## Copiar y pegar en 7 pasos
1. Copia `Domain/Cuenta.cs` (saldo `decimal` y `[Timestamp] public byte[] RowVersion`) y `Domain/Movimiento.cs` (Débito/Crédito con la misma `Referencia`).
2. Copia `Infrastructure/AppDbContext.cs`: `HasPrecision(18, 2)`, índice único del número y datos semilla. Si usas solo SQL Server puedes borrar el bloque `if (Database.IsSqlite())` y `ActualizarRowVersionSiEsSqlite`; con SQLite son obligatorios.
3. Copia `Application/Common/Result.cs` (los errores esperados se devuelven, no se lanzan).
4. Copia `Application/Transferencias/` completo. Las reglas de entrada están en `Validar` (`// CAMBIA AQUÍ`).
5. Copia `Controllers/TransferenciasController.cs`: un `switch` traduce cada `TipoError` a su código HTTP.
6. En `Program.cs`: `AddDbContext` (con el switch `ProveedorBd`), `AddScoped<ITransferenciaService, TransferenciaService>()`, `AddProblemDetails()`, `EnsureCreated()` y `public partial class Program { }` al final.
7. Tests: copia `BaseDatosPrueba.cs` (SQLite en memoria con transacciones de verdad) y los tres archivos de tests; `ApiFactory.cs` si pides tests de integración.

El corazón del servicio:
```csharp
var estrategia = _db.Database.CreateExecutionStrategy();          // obligatorio con EnableRetryOnFailure
return await estrategia.ExecuteAsync(() => TransferirEnTransaccionAsync(dto, ct));

// dentro de TransferirEnTransaccionAsync:
await using var transaccion = await _db.Database.BeginTransactionAsync(ct);
origen.Saldo -= dto.Monto;
destino.Saldo += dto.Monto;
_db.Movimientos.AddRange(debito, credito);
await _db.SaveChangesAsync(ct);        // UPDATE Cuentas ... WHERE Id = @id AND RowVersion = @leido
await transaccion.CommitAsync(ct);
// catch (DbUpdateConcurrencyException) -> Rollback y 409
```

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Transferencias.Api/Application/Transferencias/TransferenciaService.cs](src/Transferencias.Api/Application/Transferencias/TransferenciaService.cs) | Validar, abrir transacción, cargar cuentas, revisar saldo, debitar, acreditar, guardar 2 movimientos y confirmar; 409 si hay conflicto. | Reglas de `Validar` (monto máximo, límite diario). |
| [src/Transferencias.Api/Domain/Cuenta.cs](src/Transferencias.Api/Domain/Cuenta.cs) | Entidad con saldo y `RowVersion` para la concurrencia optimista. | Formato del número de cuenta. |
| [src/Transferencias.Api/Domain/Movimiento.cs](src/Transferencias.Api/Domain/Movimiento.cs) | Renglón del estado de cuenta; cada transferencia crea un débito y un crédito con la misma referencia. | Campos extra (canal, usuario). |
| [src/Transferencias.Api/Infrastructure/AppDbContext.cs](src/Transferencias.Api/Infrastructure/AppDbContext.cs) | Precisión de montos, índice único, semilla, fechas en UTC y el RowVersion emulado en SQLite. | Datos semilla. |
| [src/Transferencias.Api/Application/Common/Result.cs](src/Transferencias.Api/Application/Common/Result.cs) | `Result<T>` con `TipoError`: Validacion, NoEncontrado, SaldoInsuficiente, Conflicto. | Si agregas un tipo, agrégalo también al `switch` del controller. |
| [src/Transferencias.Api/Controllers/TransferenciasController.cs](src/Transferencias.Api/Controllers/TransferenciasController.cs) | `POST api/transferencias`; traduce el `Result` a 200, 400, 404, 409 o 422. | Códigos HTTP. |
| [src/Transferencias.Api/Controllers/CuentasController.cs](src/Transferencias.Api/Controllers/CuentasController.cs) | Lecturas con `AsNoTracking` para ver saldos y movimientos. | Nada. |
| [src/Transferencias.Api/Program.cs](src/Transferencias.Api/Program.cs) | Switch Sqlite/SqlServer, `EnableRetryOnFailure`, servicios, ProblemDetails y base con semilla. | `ProveedorBd` y cadenas de conexión en `appsettings.json`. |
| [src/Transferencias.Api/Transferencias.Api.http](src/Transferencias.Api/Transferencias.Api.http) | Peticiones listas: la transferencia buena y un caso por cada error. | Montos e ids. |
| [tests/Transferencias.Tests/](tests/Transferencias.Tests/) | 18 tests: éxito, saldo exacto, saldo insuficiente, 404, montos inválidos, misma cuenta, rollback real, dos conflictos de RowVersion y endpoints con sus códigos. | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `The configured execution strategy 'SqlServerRetryingExecutionStrategy' does not support user-initiated transactions` | `EnableRetryOnFailure` está activo y la transacción se abrió suelta. | Envolver todo el bloque, transacción incluida, en `CreateExecutionStrategy().ExecuteAsync(...)` (ya está así). |
| `DbUpdateConcurrencyException: The database operation was expected to affect 1 row(s), but actually affected 0 row(s)` | Otra operación guardó la misma cuenta primero y el `RowVersion` ya no coincide. | Es el comportamiento esperado: `catch`, rollback y 409. El cliente consulta el saldo y reintenta. |
| En SQLite dos operaciones a la vez se pisan el saldo y no sale ningún error | SQLite no tiene `rowversion`: la base nunca cambia el valor. | Dejar el bloque `if (Database.IsSqlite())` y `ActualizarRowVersionSiEsSqlite()` del `AppDbContext`. |
| `Transactions are not supported by the in-memory store` | Los tests usan el proveedor InMemory, que no tiene transacciones. | Usar SQLite en memoria como en `BaseDatosPrueba.cs` (la conexión tiene que quedar abierta). |
| En un reintento la cuenta sale debitada dos veces | La estrategia repitió el bloque con las entidades del intento fallido todavía cargadas. | `_db.ChangeTracker.Clear()` al empezar cada intento (ya está). |
| `SQLite does not support expressions of type 'decimal' in ORDER BY clauses` | SQLite guarda `decimal` como texto. | Ordenar por otra columna (Id, fecha) o después de traer los datos. |
| Se guardó 10.56 cuando mandaron 10.555 | `decimal(18,2)` en SQL Server redondea sin avisar. | Validar máximo 2 decimales antes de guardar (lo hace `Validar`, responde 400). |
| `Unable to resolve service for type '...ITransferenciaService'` | Falta registrar el servicio. | `builder.Services.AddScoped<ITransferenciaService, TransferenciaService>();` |
| `A network-related or instance-specific error occurred` con `ProveedorBd=SqlServer` | LocalDB no está iniciado o no está instalado. | `sqllocaldb start MSSQLLocalDB`, o volver a `"Sqlite"`. |
| `CS0122: 'Program' is inaccessible due to its protection level` en los tests | Con top-level statements la clase `Program` es interna. | `public partial class Program { }` al final de `Program.cs`. |

## Cómo lo explico al evaluador
- Débito, crédito y los dos movimientos van en una transacción: o se guarda todo o no se guarda nada. Hay un test que provoca un fallo justo antes del `Commit` y comprueba que los saldos y los movimientos quedan como estaban.
- Para la concurrencia uso concurrencia optimista con `RowVersion`: EF manda el `UPDATE` con `WHERE RowVersion = @leido`; si otra operación guardó primero, afecta 0 filas, EF lanza `DbUpdateConcurrencyException` y respondo 409 sin tocar nada.
- Los errores esperados no son excepciones: el servicio devuelve un `Result` con el tipo de error y el controller lo traduce a 400, 404, 422 o 409 con ProblemDetails; solo lo inesperado llega al middleware como 500.
- Los tests usan SQLite en memoria y no el proveedor InMemory, porque InMemory no tiene transacciones y el test del rollback no probaría nada.

Probado contra LocalDB: 20 transferencias de 1,000 lanzadas a la vez desde la cuenta 1 (con 8,499.50) dieron 8 respuestas 200 y 12 respuestas 422; la cuenta quedó en 499.50 y la suma de las cuentas siguió en 15,000.

Si preguntan por la alternativa pesimista: bloquear la fila al leer (`SELECT ... WITH (UPDLOCK, ROWLOCK)`) o hacer el débito en un solo `UPDATE Cuentas SET Saldo = Saldo - @monto WHERE Id = @id AND Saldo >= @monto` y revisar las filas afectadas. Es más simple, pero la optimista no bloquea a nadie mientras se lee.

## Comandos
```bash
cd 08-transferencia-entre-cuentas
dotnet build Transferencias.sln
dotnet test Transferencias.sln                     # 18 tests (SQLite en memoria, no necesita SQL Server)
dotnet test --filter "FullyQualifiedName~ConcurrenciaTests"

dotnet run --project src/Transferencias.Api        # http://localhost:5080/swagger con SQLite (crea transferencias.db)
dotnet run --project src/Transferencias.Api -- --ProveedorBd=SqlServer   # la misma API contra LocalDB

# Empezar de cero
rm src/Transferencias.Api/transferencias.db
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE TransferenciasEntreCuentasDb"
```
