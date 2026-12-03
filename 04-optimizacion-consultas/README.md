# 04 - Optimización de consultas (SQL Server y EF Core)

## Enunciado
> El reporte de movimientos y la pantalla de clientes están lentos. Con una base de 50,000 clientes, 100,000 cuentas y 1,000,000 de transacciones:
> - Encuentra por qué son lentas las consultas (índices, consultas no SARGables, `SELECT *`, cursores, `OR`, `IN`/`EXISTS`, paginación) y optimízalas midiendo antes y después con el plan de ejecución y `SET STATISTICS IO/TIME`.
> - Revisa el código de EF Core: N+1, tracking innecesario, columnas de más, paginación y filtros en memoria, producto cartesiano con `Include`, actualizaciones masivas.
> - Documenta cada caso: consulta lenta, por qué es lenta, versión optimizada y mejora medida.

`sql/` tiene los scripts de SQL Server (crear base, generar datos, 11 casos lenta vs optimizada, diagnóstico de índices). `efcore/` tiene una consola que mide cada patrón de EF Core contra esa misma base y tests con SQLite que comprueban que la versión optimizada devuelve lo mismo que la lenta.

## Copiar y pegar en 7 pasos
1. **Medir antes**: en SSMS, `Ctrl+M` (incluir plan real) y arriba de la consulta `SET STATISTICS IO, TIME ON;`. Anota las **logical reads** de la pestaña Messages: es la métrica que no cambia entre corridas.
2. **Leer el plan** (de derecha a izquierda): busca `Table Scan` / `Clustered Index Scan` sobre tablas grandes, `Key Lookup` con muchas filas, `Sort`, flechas gruesas y el triángulo amarillo (conversión implícita).
3. **Revisar el WHERE**: la columna sola a un lado del operador y con el mismo tipo que el valor. Reescribe con los ejemplos del CASO 5 y 6 de [sql/03-consultas-lentas-vs-optimizadas.sql](sql/03-consultas-lentas-vs-optimizadas.sql).
4. **Crear el índice**: columnas de igualdad primero, después las de rango u `ORDER BY`, y en `INCLUDE` las que solo se muestran. Copia el formato del PASO 5 de [sql/04-indices.sql](sql/04-indices.sql) (idempotente, con `IF NOT EXISTS`).
5. **Medir después** con lo mismo del paso 1 y anotar "antes → después" en lecturas.
6. **En EF Core**: mira el SQL con `.ToQueryString()` o con `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` en `Logging:LogLevel`, y aplica la versión OPTIMIZADA de cada caso de [efcore/OptimizacionEf/Casos.cs](efcore/OptimizacionEf/Casos.cs).
7. **Si sospechas N+1**: agrega el `ContadorDeComandos` de [efcore/OptimizacionEf/Modelo/BancoContext.cs](efcore/OptimizacionEf/Modelo/BancoContext.cs) con `.AddInterceptors(contador)` y compara cuántos comandos manda cada versión.

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [sql/01-crear-base-y-tablas.sql](sql/01-crear-base-y-tablas.sql) | Crea `BancoOptimizacion` con Clientes, Cuentas y Transacciones **sin** índices útiles (Transacciones es un heap). | Nombre de la base. |
| [sql/02-generar-datos.sql](sql/02-generar-datos.sql) | 1,150,000 filas en ~5 s con una tabla de números (sin bucles). | Cantidad de filas (un `CROSS JOIN` más o menos). |
| [sql/03-consultas-lentas-vs-optimizadas.sql](sql/03-consultas-lentas-vs-optimizadas.sql) | Los 11 casos: lenta, por qué, índice o reescritura, optimizada. Se puede repetir (el PASO 0 borra los índices). | Nada; copia el patrón que necesites. |
| [sql/04-indices.sql](sql/04-indices.sql) | Índices que SQL Server echa de menos, uso de índices, consultas más caras del caché, fragmentación e índices finales. | Las consultas sirven tal cual en cualquier base. |
| [efcore/OptimizacionEf/Casos.cs](efcore/OptimizacionEf/Casos.cs) | Cada patrón de EF Core en versión LENTA y OPTIMIZADA. | Entidades y campos. |
| [efcore/OptimizacionEf/Modelo/BancoContext.cs](efcore/OptimizacionEf/Modelo/BancoContext.cs) | Entidades mapeadas a las tablas del script (con `IsUnicode(false)` para las columnas VARCHAR) y el contador de comandos. | Tus entidades. |
| [efcore/OptimizacionEf/Program.cs](efcore/OptimizacionEf/Program.cs) | Mide cada caso (ms, comandos, filas, memoria) e imprime el SQL con `ToQueryString`. | La cadena de conexión (o pásala como argumento). |
| [efcore/OptimizacionEf.Tests/CasosTests.cs](efcore/OptimizacionEf.Tests/CasosTests.cs) | 8 tests con SQLite en memoria: misma respuesta y cantidad de comandos (11 vs 1 en el N+1, 3 con `AsSplitQuery`, 1 con `ExecuteUpdate`). | Datos de prueba. |

## SQL Server: consulta lenta vs optimizada
Medido en LocalDB con los datos de `02-generar-datos.sql`. Las **lecturas lógicas** (páginas de 8 KB) son la medida estable; los milisegundos cambian según la máquina.

| # | Consulta lenta | Por qué es lenta | Versión optimizada | Mejora medida (lecturas lógicas) |
|---|---|---|---|---|
| 1 | Buscar una transacción por Id en una tabla sin PK. | Es un heap: sin índice clustered lee toda la tabla (Table Scan). | `PRIMARY KEY CLUSTERED (TransaccionId)`. | 14,276 → **3** |
| 2 | Cliente por cédula. | Sin índice en `Documento`: recorre los 50,000 clientes. | `CREATE UNIQUE NONCLUSTERED INDEX ... (Documento)`. | 796 → **5** |
| 3 | Extracto de una cuenta desde una fecha, ordenado. | Scan del millón de filas + Sort. | Índice compuesto `(CuentaId, Fecha)`: igualdad primero, rango después (y ya sale ordenado). | 14,308 → **18** |
| 4 | Resumen del mes por tipo (`GROUP BY Tipo`). | Scan. Con índice solo en `Fecha` lo **ignora**: necesitaría ~42,500 Key Lookups (tipping point). | `INDEX (Fecha) INCLUDE (CuentaId, Tipo, Monto)`: índice cubriente. | 14,308 → 14,308 sin INCLUDE → **247** |
| 5 | `WHERE YEAR(Fecha) = 2026 AND MONTH(Fecha) = 1`. | Función sobre la columna: no es SARGable, recorre todo el índice. | `WHERE Fecha >= '2026-01-01' AND Fecha < '2026-02-01'`. | 5,718 → **247** |
| 5b | `WHERE LEFT(Documento, 8) = '00100012'`. | Igual: función sobre la columna. | `WHERE Documento LIKE '00100012%'`. | 157 → **6** |
| 6 | `WHERE NumeroCuenta = 1000067890` (número contra VARCHAR). | Conversión implícita de **la columna** (`CONVERT_IMPLICIT`): Scan. Igual con un parámetro NVARCHAR (`AddWithValue`). | Valor del mismo tipo: `'1000067890'` / `SqlDbType.VarChar` / `IsUnicode(false)` en EF. | 724 (NVARCHAR: 302) → **5** |
| 7 | `SELECT *` de un rango de fechas. | Pide columnas que no están en el índice: un Key Lookup por fila. | Solo las columnas que usa la pantalla (las cubre el índice del caso 4). | 539 → **4** |
| 8 | Cursor que aplica el interés cuenta por cuenta. | 60,000 FETCH + 60,000 UPDATE, cada uno con su plan, bloqueo y log. | Un solo `UPDATE ... SET Saldo = Saldo + ROUND(Saldo * CASE ... END, 2)`. | 420,722 lecturas / 1,141 ms → **724 / 138 ms** |
| 9 | Búsqueda por cédula **o** número de cuenta (`OR` entre dos tablas). | Ningún índice resuelve el `OR`: une todo y filtra al final (Hash Match). | Dos búsquedas con índice unidas con `UNION`. | 1,520 → **21** |
| 10 | Clientes con transacciones altas: `JOIN + DISTINCT` vs `IN` vs `EXISTS`. | No era lenta: los tres generan el mismo plan. | `EXISTS` para "tiene al menos uno"; `JOIN` si necesitas columnas de la otra tabla. | 311 los tres |
| 10b | `NOT IN (SELECT CuentaDestinoId ...)` con una columna que admite NULL. | **Resultado incorrecto**: devuelve 0 filas (con un NULL, `NOT IN` nunca es verdadero) y además es caro. | `NOT EXISTS` + índice en la FK `CuentaDestinoId`. | 300,176 lecturas y 0 filas → **2,961 lecturas y 50,000 filas** |
| 11 | Página 50 con `OFFSET/FETCH` ordenada por nombre. | Sin índice para el `ORDER BY`: lee y ordena los 50,000. | `INDEX (Nombre, ClienteId) INCLUDE (Documento, Ciudad)`. | 796 → **19** |
| 11b | Página 2,400 con `OFFSET`. | OFFSET lee y descarta todas las filas anteriores (48,000). | Paginación por clave (keyset): `WHERE (Nombre, ClienteId) > (último visto)`. | 561 → **6** |

## EF Core: código lento vs optimizado
Medido con `dotnet run -c Release` contra la misma base (segunda corrida de cada caso, DbContext nuevo en cada una).

| # | Código lento | Por qué es lento | Versión optimizada | Mejora medida |
|---|---|---|---|---|
| 1 | `foreach` que consulta las cuentas de cada cliente (500 clientes). | N+1: 1 consulta + 1 por cliente = 501 viajes a la base. | `Select` con `c.Cuentas.Count` y `Sum` (lo calcula SQL). `Include` es el término medio. | 818 ms, 501 comandos → **9 ms, 1 comando** (Include: 66 ms) |
| 2 | Leer 50,000 movimientos con tracking para un reporte. | El ChangeTracker guarda una copia de cada entidad para detectar cambios. | `AsNoTracking()`, y mejor aún `Select` a un DTO con 4 columnas. | 1,054 ms / 63 MB → 188 ms / 27 MB → **121 ms / 17 MB** |
| 3 | `ToListAsync()` y después `Skip/Take`. | Trae los 50,000 clientes para mostrar 20. | `Skip/Take` antes de materializar → `OFFSET/FETCH`. | 348 ms / 33 MB → **2 ms / 0.1 MB** |
| 4 | `ToListAsync()` (o `AsEnumerable()`, o un repositorio que devuelve `IEnumerable`) y después el `Where`. | Trae las 100,000 cuentas y filtra en C#. | El `Where`/`FirstOrDefaultAsync` va en la consulta → `WHERE` con índice. | 241 ms / 52 MB → **2 ms / 0.1 MB** |
| 5 | `Include` de dos colecciones (enviadas y recibidas) para 2,000 cuentas. | Producto cartesiano: SQL Server manda 133,330 filas con las columnas de la cuenta repetidas. | `AsSplitQuery()`: 3 consultas, ~35,000 filas. | 1,143 ms / 144 MB → **435 ms / 36 MB** |
| 6 | Cargar 8,000 cuentas, restar la comisión y `SaveChanges`. | Un `UPDATE` por fila (en lotes de 42): 192 comandos y todo el ChangeTracker. | `ExecuteUpdateAsync(s => s.SetProperty(c => c.Saldo, c => c.Saldo - 50))`. | 991 ms, 192 comandos → **50 ms, 1 comando** |
| 7 | Cargar 1,371 movimientos y `RemoveRange` + `SaveChanges`. | Trae las filas solo para borrarlas, un `DELETE` por fila (34 comandos). | `ExecuteDeleteAsync()`: un `DELETE ... WHERE`. | 268 ms / 9 MB, 34 comandos → **164 ms / 0.1 MB, 1 comando** |
| 8 | No saber qué SQL manda EF. | Se optimiza a ciegas. | `.ToQueryString()` (sin ejecutar) o el log `Microsoft.EntityFrameworkCore.Database.Command`. | La consola imprime el SQL de los casos 1 y 3. |

El caso 7 mejora menos en tiempo porque cada fila borrada también se borra de los 4 índices de Transacciones: el ahorro grande es en viajes y memoria.

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `'sqlcmd' is not recognized` | No está instalado o no está en el PATH. | Abre los scripts en SSMS o Azure Data Studio y ejecútalos con F5, en orden. |
| `A network-related or instance-specific error ... error: 50 - Local Database Runtime error` | LocalDB no está iniciado. | `sqllocaldb start MSSQLLocalDB` (y `sqllocaldb info` para ver las instancias). |
| `Ya hay datos. Corre primero 01-crear-base-y-tablas.sql` | Se corrió el 02 dos veces. | Corre el 01 (borra y crea la base) y después el 02. |
| `Cannot drop database "BancoOptimizacion" because it is currently in use` | Hay una conexión abierta y el script se cambió. | El 01 ya usa `SET SINGLE_USER WITH ROLLBACK IMMEDIATE`; si lo quitaste, cierra las pestañas de SSMS conectadas a esa base. |
| `VIEW SERVER STATE permission was denied` en el CASO 8 o en el 04 | Las vistas `sys.dm_*` piden ese permiso (en un servidor de la empresa). | Pide el permiso o mide el cursor solo con el tiempo (`SYSDATETIME()`). |
| `Cannot open database "BancoOptimizacion" requested by the login` (consola EF) | La base no existe todavía. | Corre `sql/01` y `sql/02` antes de `dotnet run`. |
| `The LINQ expression '...' could not be translated` | Hay algo en el `Where`/`Select` que EF no sabe pasar a SQL (un método propio de C#, por ejemplo). | Reescríbelo con operaciones que EF traduce, o filtra primero en SQL y aplica eso en memoria sobre pocas filas. |
| `Cannot perform an aggregate function on an expression containing an aggregate or a subquery` | `Sum` sobre una expresión que tiene `Count` de una colección. | Proyecta los conteos con `Select` y suma en memoria (ver `FilasDelProductoCartesiano`). |
| Warning `Compiling a query which loads related collections for more than one collection navigation` | `Include` de 2+ colecciones sin decir cómo dividir la consulta. | `.AsSplitQuery()` / `.AsSingleQuery()` o `UseQuerySplittingBehavior(...)` al configurar el proveedor. |
| `SQLite cannot apply aggregate operator 'Sum' on expressions of type 'decimal'` (tests) | SQLite guarda `decimal` como texto. | En los tests, `BancoContextSqlite` lo convierte a `double` (solo para SQLite). |
| `A second operation was started on this context instance before a previous operation completed` | Dos consultas a la vez sobre el mismo DbContext (por ejemplo `Task.WhenAll`). | Un `await` a la vez, o un DbContext por tarea. |

## Cómo lo explico al evaluador
- Antes de tocar nada medí: plan de ejecución real y `SET STATISTICS IO`, usando las lecturas lógicas como métrica porque no dependen de la caché ni de la máquina.
- La mayoría de los problemas eran de índices (falta el clustered, el de la FK, el compuesto en el orden correcto, el `INCLUDE` para no hacer Key Lookups) o de consultas que no pueden usar el índice: funciones sobre la columna, tipos distintos, `OR` entre tablas.
- En EF Core los errores típicos son traer más de lo que se usa: N+1, tracking en lecturas, `ToList()` antes del `Where` o del `Skip/Take`; se arreglan proyectando con `Select` y dejando que SQL filtre, pagine y agregue.
- Cada cambio quedó con su medición antes y después, y los tests verifican que la versión optimizada devuelve lo mismo que la original.

## Comandos
```bash
cd 04-optimizacion-consultas

# 1. Base y datos (LocalDB). Con otro servidor cambia "(localdb)\MSSQLLocalDB" por "." o "servidor\instancia".
sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/01-crear-base-y-tablas.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/02-generar-datos.sql                 # ~5-10 s

# 2. Los 11 casos con STATISTICS IO/TIME (o en SSMS: Ctrl+M y F5, pestañas Messages y Execution plan)
sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/03-consultas-lentas-vs-optimizadas.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/04-indices.sql

# 3. EF Core
cd efcore
dotnet test                                          # 8 tests, SQLite en memoria (no necesita SQL Server)
dotnet run --project OptimizacionEf -c Release       # mide los 7 casos contra BancoOptimizacion
dotnet run --project OptimizacionEf -c Release -- "Server=.;Database=BancoOptimizacion;Trusted_Connection=True;TrustServerCertificate=True"

# 4. Borrar la base al terminar (~300 MB)
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE BancoOptimizacion SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE BancoOptimizacion;"
```
