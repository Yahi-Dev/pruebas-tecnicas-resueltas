# 14 - El mismo CRUD con ADO.NET y con Dapper

## Enunciado
> Implementa el CRUD de cuentas bancarias contra SQL Server dos veces: con ADO.NET clásico (`SqlConnection`, `SqlCommand` con parámetros, `SqlDataReader`) y con Dapper. Incluye llamadas a procedimientos almacenados y una transferencia dentro de una transacción. Explica cuándo conviene EF Core, Dapper o ADO.NET.

API en el puerto 5140 con una interfaz `ICuentasRepositorio` y dos implementaciones, `CuentasRepositorioAdo` y `CuentasRepositorioDapper`, que se eligen en `appsettings.json` sin tocar el controller. La transferencia se puede hacer de dos formas: con la transacción manejada desde C# (`BeginTransaction`/`Commit`/`Rollback` y `UPDLOCK`) o con el procedimiento `sp_Transferir` (`BEGIN TRAN` + `TRY/CATCH` en T-SQL). Los 47 tests corren las mismas pruebas contra las dos implementaciones, sobre una base temporal en LocalDB que se crea y se borra sola.

## Copiar y pegar en 7 pasos
1. Crea la base: `sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -b -i sql/01-crear-base.sql -i sql/02-esquema.sql -i sql/03-datos.sql` (o abre los tres en SSMS y ejecútalos en orden).
2. `dotnet new webapi -n CuentasSql.Api -f net8.0 --use-controllers`, y luego `dotnet add package Dapper --version 2.1.66` y `dotnet add package Microsoft.Data.SqlClient --version 5.2.3`.
3. Copia `Datos/Modelos.cs`, `Datos/ICuentasRepositorio.cs` y `Datos/ErroresSql.cs` (excepciones, `FabricaConexiones` y los números de error de SQL Server).
4. Copia el repositorio que pida la prueba: [CuentasRepositorioAdo.cs](src/CuentasSql.Api/Datos/CuentasRepositorioAdo.cs) o [CuentasRepositorioDapper.cs](src/CuentasSql.Api/Datos/CuentasRepositorioDapper.cs). Si piden los dos, copia ambos.
5. Copia `Errores/ManejadorErrores.cs`, `Controllers/CuentasController.cs` y `Program.cs` (PASO 1 a 3). Pon tu cadena en `ConnectionStrings:Banco` y elige `"AccesoDatos": "Ado"` o `"Dapper"`.
6. `dotnet run --project src/CuentasSql.Api` y prueba con [CuentasSql.Api.http](src/CuentasSql.Api/CuentasSql.Api.http) o con Swagger (`http://localhost:5140/swagger`).
7. Tests: copia `tests/CuentasSql.Tests`. Crean su propia base con los mismos scripts y la borran al terminar.

### ADO.NET y Dapper, la misma consulta
```csharp
// ADO.NET: todo a mano
await using var conexion = new SqlConnection(cadena);
await using var comando = new SqlCommand("SELECT Id, Titular, Saldo FROM dbo.Cuentas WHERE Id = @Id", conexion);
comando.Parameters.Add("@Id", SqlDbType.Int).Value = id;
await conexion.OpenAsync();
await using var lector = await comando.ExecuteReaderAsync();
Cuenta? cuenta = null;
if (await lector.ReadAsync())
    cuenta = new Cuenta { Id = lector.GetInt32(0), Titular = lector.GetString(1), Saldo = lector.GetDecimal(2) };

// Dapper: el mismo SQL; los parámetros salen de un objeto y las columnas se copian a las propiedades por nombre
await using var conexion = new SqlConnection(cadena);
var cuenta = await conexion.QuerySingleOrDefaultAsync<Cuenta>(
    "SELECT Id, Titular, Saldo FROM dbo.Cuentas WHERE Id = @Id", new { Id = id });
```

| Tarea | ADO.NET | Dapper |
|---|---|---|
| Varias filas | `ExecuteReaderAsync` + `while (ReadAsync)` | `QueryAsync<T>` |
| Una fila o ninguna | `ReadAsync() ? Leer(lector) : null` | `QuerySingleOrDefaultAsync<T>` |
| Un valor | `ExecuteScalarAsync` | `ExecuteScalarAsync<T>` |
| INSERT / UPDATE / DELETE | `ExecuteNonQueryAsync` (devuelve las filas afectadas) | `ExecuteAsync` (lo mismo) |
| Parámetros | `Parameters.Add("@x", SqlDbType...).Value = ...` | `new { X = ... }` |
| `NULL` | `DBNull.Value` | `null` |
| Procedimiento | `CommandType = CommandType.StoredProcedure` | `commandType: CommandType.StoredProcedure` |
| Parámetro OUTPUT | `Direction = ParameterDirection.Output` y leer `.Value` | `DynamicParameters` + `Get<T>("x")` |
| Transacción | `new SqlCommand(sql, conexion, transaccion)` | `transaction: transaccion` |
| Lote de filas | Un ciclo | Una lista de objetos: se ejecuta una vez por elemento |

## Cuándo usar EF Core, Dapper o ADO.NET
| | EF Core | Dapper | ADO.NET |
|---|---|---|---|
| Qué es | ORM completo: LINQ a SQL, seguimiento de cambios, migraciones | Micro-ORM: tú escribes el SQL y él mapea | La base de todo: conexión, comando y lector |
| SQL | Lo genera (puedes ver el SQL con logging o `ToQueryString()`) | Lo escribes tú | Lo escribes tú |
| Velocidad | Buena con `AsNoTracking`, proyecciones y `ExecuteUpdate` | Casi igual que ADO.NET | La máxima |
| Código | El menos | Poco | Mucho y repetitivo |
| Úsalo para | CRUD y reglas de negocio con relaciones, el día a día de una aplicación | Reportes y consultas complejas, procedimientos existentes, rutas calientes de lectura | `SqlBulkCopy`, streaming de millones de filas, control fino de tipos y tamaños, sistemas que ya lo usan |
| Evítalo si | Son consultas de reportes muy específicas o todo vive en procedimientos | Hay muchas escrituras con relaciones (no hay seguimiento de cambios) | Es un CRUD normal: es código que nadie quiere mantener |

En la práctica se combinan: EF Core para el CRUD y Dapper (sobre la misma conexión, `db.Database.GetDbConnection()`) para los reportes pesados. Los tres usan parámetros, así que los tres protegen de la inyección SQL si no concatenas texto.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [sql/01-crear-base.sql](sql/01-crear-base.sql) | Crea la base `CuentasDapperAdo` y deja la sesión en ella. | Nombre de la base. |
| [sql/02-esquema.sql](sql/02-esquema.sql) | Tablas `Cuentas` y `Movimientos` con `CHECK`, `UNIQUE` y FK; `sp_Cuentas_Crear` (OUTPUT) y `sp_Transferir` (transacción + `THROW` 50001-50004). | Columnas, reglas y mensajes. |
| [sql/03-datos.sql](sql/03-datos.sql) | 4 cuentas de ejemplo (la 3 con saldo 0 y la 4 inactiva). | Datos. |
| [src/CuentasSql.Api/Datos/CuentasRepositorioAdo.cs](src/CuentasSql.Api/Datos/CuentasRepositorioAdo.cs) | CRUD y transferencia con ADO.NET: parámetros con tipo, lector, OUTPUT, `SqlTransaction` con `UPDLOCK`. | SQL y mapeo en `Leer`. |
| [src/CuentasSql.Api/Datos/CuentasRepositorioDapper.cs](src/CuentasSql.Api/Datos/CuentasRepositorioDapper.cs) | Lo mismo con Dapper: `QueryAsync`, `DynamicParameters`, `ExecuteAsync` con lista y transacción. | SQL. |
| [src/CuentasSql.Api/Datos/ErroresSql.cs](src/CuentasSql.Api/Datos/ErroresSql.cs) | Excepciones, `FabricaConexiones` y la traducción de `SqlException.Number` (2627, 2601, 547 y 5000x). | Números y mensajes propios. |
| [src/CuentasSql.Api/Errores/ManejadorErrores.cs](src/CuentasSql.Api/Errores/ManejadorErrores.cs) | Excepción → ProblemDetails 404/409/422. | Nada. |
| [src/CuentasSql.Api/Program.cs](src/CuentasSql.Api/Program.cs) | Cadena de conexión, switch `AccesoDatos`, manejo de errores y enums como texto. | `appsettings.json`. |
| [tests/CuentasSql.Tests/BaseDeDatosFixture.cs](tests/CuentasSql.Tests/BaseDeDatosFixture.cs) | Base temporal: la crea, corre los scripts partiendo por `GO` y la borra. | Servidor (variable `CUENTAS_SQL_SERVIDOR`). |
| [tests/CuentasSql.Tests/RepositoriosTests.cs](tests/CuentasSql.Tests/RepositoriosTests.cs) | Las mismas pruebas con `[InlineData("Ado")]` y `[InlineData("Dapper")]`, 20 transferencias en paralelo y dos errores de ADO.NET provocados. | Casos. |
| [tests/CuentasSql.Tests/ApiTests.cs](tests/CuentasSql.Tests/ApiTests.cs) | Endpoints con WebApplicationFactory: 200, 201, 400, 404, 409 y 422. | Rutas. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `The parameterized query '(@Titular nvarchar(4000))SELECT ...' expects the parameter '@Titular', which was not supplied.` | En ADO.NET se pasó un `null` de C# como valor del parámetro. | `(object?)valor ?? DBNull.Value`. En Dapper `null` sí funciona. |
| `Procedure or function 'sp_Cuentas_Crear' expects parameter '@NumeroCuenta', which was not supplied.` | Falta `CommandType.StoredProcedure` (o el nombre del parámetro no coincide). | `CommandType = CommandType.StoredProcedure` / `commandType: CommandType.StoredProcedure`. |
| `BeginExecuteReader requires the command to have a transaction when the connection assigned to the command is in a pending local transaction.` | Hay una transacción abierta y un comando no la lleva. | `new SqlCommand(sql, conexion, transaccion)` o `transaction: transaccion` en Dapper, en **todos** los comandos. |
| `Invalid operation. The connection is closed.` (en `BeginTransaction`) o `ExecuteReader requires an open and available Connection. The connection's current state is closed.` | La conexión no se abrió. | `await conexion.OpenAsync()` antes. Dapper abre solo para consultas sueltas, no para transacciones. |
| `The INSERT statement conflicted with the CHECK constraint "CK_Cuentas_Tipo"` | Con Dapper se mandó un enum: lo envía como número (`0`, `1`). | `Tipo = datos.Tipo.ToString()`. |
| `Violation of UNIQUE KEY constraint 'UQ_Cuentas_NumeroCuenta'. Cannot insert duplicate key in object 'dbo.Cuentas'.` | Número de cuenta repetido (error 2627). | Se traduce a `ConflictoException` → 409. |
| `The DELETE statement conflicted with the REFERENCE constraint "FK_Movimientos_Cuentas"` | La cuenta tiene movimientos (error 547). | 409; en banca se desactiva (`Activa = 0`), no se borra. |
| `A network-related or instance-specific error occurred while establishing a connection to SQL Server` | LocalDB no está instalado o el servidor de la cadena no existe. | `sqllocaldb info` / `sqllocaldb start MSSQLLocalDB`; o cambia la cadena (con Docker: `Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True`). |
| `A connection was successfully established with the server, but then an error occurred during the login process. (provider: SSL Provider, error: 0 - The certificate chain was issued by an authority that is not trusted.)` | Desde Microsoft.Data.SqlClient 4, `Encrypt=True` es el valor por defecto. | `TrustServerCertificate=True` en desarrollo (ya está); en producción, un certificado válido. |
| `Cannot open database "CuentasDapperAdo" requested by the login. The login failed.` | No se corrió `01-crear-base.sql`. | Paso 1. |
| `Data is Null. This method or property cannot be called on Null values.` | `lector.GetString` sobre una columna en `NULL`. | `lector.IsDBNull(i) ? null : lector.GetString(i)`. |
| 400 `The JSON value could not be converted ... BytePositionInLine` al probar con `curl -d` y tildes | La consola de Windows mandó el texto en otra codificación. | Usa el `.http`, Swagger o `curl --data-binary @archivo.json` con el archivo en UTF-8. |

## Cómo lo explico al evaluador
- Separé el acceso a datos detrás de `ICuentasRepositorio` y lo implementé dos veces; el controller no cambia y los mismos tests pasan con las dos, así que se comportan igual.
- Todo va con parámetros, nunca concatenando texto: eso evita la inyección SQL (hay un test que lo intenta) y deja que SQL Server reutilice el plan. Abro la conexión lo más tarde posible y la cierro con `await using`; el pool la reutiliza.
- La transferencia es todo o nada: desde C# con una `SqlTransaction` que pasa a cada comando, o en un procedimiento con `BEGIN TRAN`, `TRY/CATCH` y `XACT_ABORT`. En los dos casos leo el saldo con `UPDLOCK`, y el test de 20 transferencias al mismo tiempo muestra que no se gasta dos veces el mismo saldo.
- Los errores de SQL Server se traducen por número (2627 duplicado, 547 llave foránea, `THROW` 5000x de negocio) a 409, 404 o 422; lo demás es un 500 sin detalles internos. Para el día a día usaría EF Core, Dapper para reportes y procedimientos, y ADO.NET solo donde haga falta control total.

## Comandos
```bash
cd 14-dapper-y-ado-net
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -b -i sql/01-crear-base.sql -i sql/02-esquema.sql -i sql/03-datos.sql
dotnet run --project src/CuentasSql.Api           # http://localhost:5140/swagger
dotnet test                                       # 47 tests (crean y borran su propia base en LocalDB)
dotnet test --filter "FullyQualifiedName~Transferir"
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE CuentasDapperAdo SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE CuentasDapperAdo"   # borrar la base
```
