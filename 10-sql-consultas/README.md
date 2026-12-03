# 10 - Consultas SQL (SQL Server)

## Enunciado
> Con un esquema bancario (clientes, cuentas, transacciones, empleados) crea las tablas con llaves e índices, carga datos de prueba y resuelve: JOINs, GROUP BY con HAVING, subconsultas, CTE, funciones de ventana (ROW_NUMBER, RANK, SUM OVER), top N por grupo, duplicados, segundo salario más alto, un stored procedure de transferencia con BEGIN TRAN / COMMIT / ROLLBACK y TRY/CATCH, una vista y un trigger de auditoría. Explica también las diferencias principales con Oracle.

Todo está probado en SQL Server 2019 (LocalDB). Cada consulta de `03-consultas.sql` trae la pregunta, la consulta y el resultado real con los datos de `02-datos.sql`, para comprobar que lo que escribes da lo mismo.

## Copiar y pegar en 5 pasos
1. Corre `01-esquema.sql`: crea la base `BancoSql` y las 6 tablas (se puede repetir; borra y vuelve a crear).
2. Corre `02-datos.sql`: 4 sucursales, 12 clientes, 15 cuentas, 46 transacciones y 10 empleados, con casos raros a propósito (cliente sin cuentas, duplicados, NULL, empates de salario).
3. Busca en la tabla de abajo lo que te piden, abre `03-consultas.sql` en ese número, selecciónala y F5. Cambia nombres de tabla y columnas a los de tu enunciado.
4. Para vista y trigger copia `04-vista-y-trigger.sql`; para el procedimiento, `05-procedimiento-transferencia.sql` (trae las pruebas de cada error).
5. Si la prueba es en Oracle, la sintaxis equivalente está en `06-equivalentes-oracle.sql` y la tabla de diferencias al final de este README.

### Qué consulta copiar
| Te piden... | Patrón | Número en 03 |
|---|---|---|
| Datos de varias tablas | `INNER JOIN` | 1 |
| Los que NO tienen algo (clientes sin cuentas) | `LEFT JOIN ... WHERE x IS NULL` o `NOT EXISTS` | 2, 11 |
| Contar incluyendo los que tienen cero | `LEFT JOIN` con la condición en el `ON` + `COUNT(columna)` | 3 |
| Empleado y su jefe / organigrama | Self join / CTE recursivo | 4, 15 |
| Totales por cliente, mes, sucursal | `GROUP BY` | 5, 7, 9 |
| Grupos que cumplen algo ("más de una cuenta") | `HAVING` | 6, 8 |
| Mayor que el promedio | Subconsulta escalar | 10 |
| El último movimiento de cada cuenta | Subconsulta correlacionada o `ROW_NUMBER` | 12, 22 |
| Clasificar en rangos | CTE + `CASE` | 14 |
| Ranking con empates | `RANK` / `DENSE_RANK` | 16 |
| Saldo acumulado | `SUM() OVER (ORDER BY ...)` | 17 |
| Porcentaje del total del grupo | `SUM() OVER (PARTITION BY ...)` | 18 |
| Comparar con la fila o el mes anterior | `LAG` / `LEAD` | 19, 20 |
| Promedio móvil | `AVG() OVER (ROWS BETWEEN 2 PRECEDING AND CURRENT ROW)` | 21 |
| Top N por grupo | `ROW_NUMBER() OVER (PARTITION BY ...)` dentro de un CTE | 22 |
| Top N con empates | `TOP (n) WITH TIES` | 23 |
| Encontrar duplicados | `GROUP BY ... HAVING COUNT(*) > 1` | 24, 25 |
| Borrar duplicados dejando uno | CTE con `ROW_NUMBER` + `DELETE` | 26 |
| Segundo (o N-ésimo) salario más alto | `MAX < MAX`, `DENSE_RANK`, por departamento | 27, 28, 29 |
| Paginación | `OFFSET ... FETCH NEXT` | 30 |
| Meses como columnas | `SUM(CASE WHEN ...)` | 31 |
| Valores nulos | `ISNULL`, `COALESCE`, `IS NULL` | 32 |

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [01-esquema.sql](01-esquema.sql) | Tablas con PK, FK (incluida una a la misma tabla), UNIQUE, CHECK, DEFAULT con nombre e índices para las FK y el estado de cuenta. | Tablas y columnas de tu enunciado. |
| [02-datos.sql](02-datos.sql) | Datos chicos y conocidos; el saldo se calcula con un `UPDATE ... FROM` sobre las transacciones. | Datos que necesites para tus casos. |
| [03-consultas.sql](03-consultas.sql) | 32 consultas con su resultado real y la idea clave de cada una. | Nombres de tablas y filtros. |
| [04-vista-y-trigger.sql](04-vista-y-trigger.sql) | Vista de resumen de cuentas y trigger `AFTER UPDATE` que audita cada cambio de saldo (probado con un UPDATE de varias filas). | Columnas que audites. |
| [05-procedimiento-transferencia.sql](05-procedimiento-transferencia.sql) | `sp_TransferirFondos`: `XACT_ABORT`, validaciones con `THROW`, `UPDLOCK`, débito, crédito, dos movimientos, `COMMIT`; `CATCH` con `ROLLBACK` y `THROW`. Trae 7 pruebas. | Reglas de negocio (PASO 3). |
| [06-equivalentes-oracle.sql](06-equivalentes-oracle.sql) | Secuencia, paginación con `ROWNUM` y `FETCH`, `NVL`, el procedimiento en PL/SQL y el trigger con `:NEW`/`:OLD`. | Solo si la prueba es en Oracle. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `Column '...Nombre' is invalid in the select list because it is not contained in either an aggregate function or the GROUP BY clause` | Una columna del `SELECT` no está agregada ni en el `GROUP BY`. | Agregarla al `GROUP BY` (o envolverla en `MAX`/`MIN`). |
| `Windowed functions can only appear in the SELECT or ORDER BY clauses` / `Invalid column name 'Posicion'` | Se filtró por `ROW_NUMBER` o por su alias en el `WHERE`. | Calcularlo en un CTE y filtrar afuera (consulta 22). |
| `The ORDER BY clause is invalid in views, inline functions, derived tables, subqueries, and common table expressions` | `ORDER BY` dentro de una vista, CTE o subconsulta. | Ordenar en el `SELECT` de afuera. |
| `Subquery returned more than 1 value` | Subconsulta con `=` que devuelve varias filas. | Usar `IN`, `EXISTS`, `TOP (1)` o un agregado. |
| `NOT IN` no devuelve ninguna fila | La subconsulta trae algún `NULL`. | Usar `NOT EXISTS` (consulta 11). |
| `Divide by zero error encountered` | El divisor da 0. | `x / NULLIF(divisor, 0)` (consulta 18). |
| `Types don't match between the anchor and the recursive part` | El CTE recursivo arma una columna con tipos distintos en cada parte. | `CAST` al mismo tipo y largo en las dos partes (consulta 15). |
| `The maximum recursion 100 has been exhausted` | Hay un ciclo en los datos o el árbol tiene más de 100 niveles. | Revisar el ciclo o `OPTION (MAXRECURSION 1000)`. |
| `The DELETE statement conflicted with the REFERENCE constraint "FK_Transacciones_Cuentas"` | La cuenta tiene movimientos. | En un banco no se borra: se cambia `Estado` a `CERRADA`. |
| `The UPDATE statement conflicted with the CHECK constraint "CK_Cuentas_Saldo"` | El saldo quedaría negativo. | Validar el saldo antes (el procedimiento responde 50006). |
| `Violation of UNIQUE KEY constraint 'UQ_Cuentas_NumeroCuenta'` | Número de cuenta repetido. | Revisar el dato; el índice es el que lo impide. |
| `Transaction count after EXECUTE indicates a mismatching number of BEGIN and COMMIT statements` | El procedimiento salió con la transacción abierta. | `SET XACT_ABORT ON` y `CATCH` con `IF @@TRANCOUNT > 0 ROLLBACK`. |
| `The ROLLBACK TRANSACTION request has no corresponding BEGIN TRANSACTION` | `ROLLBACK` sin transacción abierta. | Preguntar por `@@TRANCOUNT` antes. |
| `'CREATE VIEW' must be the first statement in a query batch` | Falta `GO` antes de `CREATE VIEW`, `TRIGGER` o `PROCEDURE`. | Poner `GO` en la línea anterior. |
| Nombres como `Ana Mart?nez` o `Ana MartÃ­nez` | Falta la `N` en el texto (`N'...'`) o `sqlcmd` leyó el archivo con otra codificación. | Usar `N'texto'` y correr `sqlcmd` con `-f 65001`. |
| `Cannot open database "BancoSql" requested by the login` | La base no existe todavía. | Correr primero `01-esquema.sql`. |

## Cómo lo explico al evaluador
- El esquema protege los datos aunque la aplicación falle: llaves foráneas, `CHECK` de saldo no negativo y montos positivos, `DECIMAL` para dinero e índices en las llaves foráneas, que SQL Server no crea solo.
- En las consultas uso `GROUP BY` para resumir y `HAVING` para filtrar grupos; las funciones de ventana cuando necesito el detalle y el total a la vez (saldo acumulado, ranking, top N por grupo), y `NOT EXISTS` en vez de `NOT IN` por los `NULL`.
- El procedimiento de transferencia valida, bloquea las cuentas con `UPDLOCK`, debita, acredita y registra los dos movimientos dentro de una transacción; con `XACT_ABORT` y `TRY/CATCH`, cualquier error hace `ROLLBACK` y se relanza con `THROW` para que la aplicación lo vea.
- La auditoría es un trigger que corre una vez por sentencia y compara `inserted` con `deleted`, así funciona igual si el `UPDATE` toca una cuenta o mil.

## Comandos
```bash
cd 10-sql-consultas
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i 01-esquema.sql -i 02-datos.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -d BancoSql -i 03-consultas.sql     # todas; en SSMS se corren una por una
sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i 04-vista-y-trigger.sql -i 05-procedimiento-transferencia.sql

# Volver a los datos originales (05 cambia saldos): repetir la primera línea. Borrar todo:
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE BancoSql"
```
Contra otro servidor: `-S nombre-servidor` y `-E` (Windows) o `-U usuario -P clave`.

## Diferencias principales con Oracle
| Tema | SQL Server | Oracle |
|---|---|---|
| Paginación | `ORDER BY ... OFFSET 10 ROWS FETCH NEXT 10 ROWS ONLY` (exige `ORDER BY`) | Igual desde 12c; antes, `ROWNUM` en dos niveles de subconsulta |
| Primeras N filas | `SELECT TOP (10) ...` | `FETCH FIRST 10 ROWS ONLY` (12c+) o `WHERE ROWNUM <= 10` |
| Autoincremento | `IDENTITY(1,1)` o `SEQUENCE` | `SEQUENCE` + `seq.NEXTVAL`, o `GENERATED AS IDENTITY` (12c+) |
| Nulos | `ISNULL(a, b)`, `COALESCE` | `NVL(a, b)`, `NVL2`, `COALESCE` |
| Texto vacío | `''` y `NULL` son distintos | `''` es `NULL` (`WHERE x = ''` nunca es verdadero) |
| Fecha actual | `GETDATE()`, `SYSDATETIME()` | `SYSDATE`, `SYSTIMESTAMP` |
| Tipo fecha | `DATE` solo fecha; `DATETIME2` fecha y hora | `DATE` guarda fecha **y hora**; `TIMESTAMP` con fracciones |
| Funciones de fecha | `DATEADD`, `DATEDIFF`, `EOMONTH`, `FORMAT` | `ADD_MONTHS`, `fecha + n`, `MONTHS_BETWEEN`, `LAST_DAY`, `TO_CHAR`, `TRUNC` |
| Concatenar | `+` o `CONCAT` | `\|\|` o `CONCAT` (solo 2 argumentos) |
| Texto | `LEN`, `CHARINDEX`, `SUBSTRING` | `LENGTH`, `INSTR`, `SUBSTR` |
| Tipos | `VARCHAR`/`NVARCHAR`, `INT`, `DECIMAL`, `BIT` | `VARCHAR2`/`NVARCHAR2`, `NUMBER`, sin `BOOLEAN` en tablas antes de 23c |
| `SELECT` sin tabla | `SELECT 1` | `SELECT 1 FROM DUAL` (antes de 23c) |
| Transacciones | Autocommit; `BEGIN TRAN` explícito | Empieza sola con el primer DML; hay que hacer `COMMIT` o `ROLLBACK` |
| Errores | `BEGIN TRY ... BEGIN CATCH`, `THROW 50001, 'msg', 1` | `EXCEPTION WHEN ... THEN`, `RAISE_APPLICATION_ERROR(-20001, 'msg')` |
| Variables | `DECLARE @x INT` | En el bloque `DECLARE x NUMBER;`, sin `@`; `:=` para asignar |
| `SELECT INTO` variable sin filas | La variable queda `NULL` | Lanza `NO_DATA_FOUND` |
| Bloqueo al leer | `WITH (UPDLOCK)` | `SELECT ... FOR UPDATE` |
| Triggers | Una vez por sentencia, tablas `inserted` y `deleted` | `FOR EACH ROW` con `:NEW` y `:OLD` (o por sentencia) |
| Lotes | `GO` separa lotes | `/` termina un bloque PL/SQL |
| Borrar si existe | `DROP TABLE IF EXISTS` | No existe antes de 23c; bloque PL/SQL con `EXCEPTION` |
| Identificadores | `[corchetes]`; con la collation por defecto no distingue mayúsculas | `"comillas dobles"`; sin comillas se guardan en MAYÚSCULAS |
| Esquemas | `dbo` dentro de una base | Esquema = usuario |
