/* PARA USAR ESTE ARCHIVO
   Qué hace: consultas típicas de prueba técnica resueltas sobre BancoSql, cada una con la pregunta, la consulta,
             el resultado que da con los datos de 02-datos.sql y la idea clave para explicarla.
   Depende de: 01-esquema.sql y 02-datos.sql (los resultados anotados son con los datos recién cargados;
               si ya corriste 05-procedimiento-transferencia.sql, algunos saldos cambian).
   Cómo usarlo: en SSMS o Azure Data Studio selecciona una consulta y F5 (o Ctrl+E) para correr solo esa.

   Índice:
     JOINs ............................ 1 a 4
     GROUP BY y HAVING ................ 5 a 9
     Subconsultas ..................... 10 a 13
     CTE (normal y recursivo) ......... 14 a 15
     Funciones de ventana ............. 16 a 21
     Top N por grupo .................. 22 a 23
     Duplicados ....................... 24 a 26
     Segundo salario más alto ......... 27 a 29
     Extras (paginación, CASE, pivote)  30 a 32

   Orden lógico en que SQL Server evalúa un SELECT (por eso un alias del SELECT no sirve en el WHERE):
     FROM/JOIN → WHERE → GROUP BY → HAVING → SELECT → DISTINCT → ORDER BY → OFFSET/TOP */

USE BancoSql;
GO
SET NOCOUNT ON;

/* =====================================================================================================
   JOINs
   ===================================================================================================== */

-- 1. INNER JOIN: cada cuenta con el nombre de su cliente y de su sucursal.
SELECT  cu.NumeroCuenta, cl.Nombre AS Cliente, s.Nombre AS Sucursal, cu.Tipo, cu.Moneda, cu.Saldo
FROM    dbo.Cuentas    AS cu
JOIN    dbo.Clientes   AS cl ON cl.ClienteId = cu.ClienteId
JOIN    dbo.Sucursales AS s  ON s.SucursalId = cu.SucursalId
ORDER BY cu.NumeroCuenta;
-- Resultado: 15 filas. INNER JOIN solo devuelve las filas que tienen pareja en las dos tablas.

-- 2. LEFT JOIN + IS NULL: clientes que no tienen ninguna cuenta.
SELECT  cl.ClienteId, cl.Nombre
FROM    dbo.Clientes AS cl
LEFT JOIN dbo.Cuentas AS cu ON cu.ClienteId = cl.ClienteId
WHERE   cu.CuentaId IS NULL;
-- Resultado: 10 | Rafael Díaz.
-- OJO: el filtro sobre la tabla de la derecha va en el WHERE con IS NULL. Si pones una condición de la tabla
-- derecha en el WHERE (por ejemplo cu.Estado = 'ACTIVA'), el LEFT JOIN se convierte en INNER JOIN sin avisar;
-- esa condición va en el ON.

-- 3. LEFT JOIN con condición en el ON: todos los clientes y cuántas cuentas ACTIVAS tiene cada uno (incluye ceros).
SELECT  cl.Nombre, COUNT(cu.CuentaId) AS CuentasActivas
FROM    dbo.Clientes AS cl
LEFT JOIN dbo.Cuentas AS cu ON cu.ClienteId = cl.ClienteId AND cu.Estado = 'ACTIVA'
GROUP BY cl.ClienteId, cl.Nombre
ORDER BY CuentasActivas DESC, cl.Nombre;
-- Resultado: 12 filas. Ana Martínez 3, María Gómez 2, Carmen Peña 1 (la otra está INACTIVA),
-- Yolanda Núñez 0 (su cuenta está CERRADA) y Rafael Díaz 0 (no tiene cuentas).
-- OJO: COUNT(cu.CuentaId) y no COUNT(*): COUNT(*) contaría 1 para los clientes sin cuentas (la fila con NULL).

-- 4. SELF JOIN: cada empleado con el nombre de su supervisor (la tabla unida consigo misma).
SELECT  e.Nombre AS Empleado, e.Departamento, ISNULL(s.Nombre, N'(sin supervisor)') AS Supervisor
FROM    dbo.Empleados AS e
LEFT JOIN dbo.Empleados AS s ON s.EmpleadoId = e.SupervisorId
ORDER BY e.EmpleadoId;
-- Resultado: 10 filas; Carlos Méndez aparece "(sin supervisor)" gracias al LEFT JOIN.


/* =====================================================================================================
   GROUP BY y HAVING
   ===================================================================================================== */

-- 5. Saldo total y cantidad de cuentas por cliente y moneda.
SELECT  cl.Nombre, cu.Moneda, COUNT(*) AS Cuentas, SUM(cu.Saldo) AS SaldoTotal
FROM    dbo.Cuentas  AS cu
JOIN    dbo.Clientes AS cl ON cl.ClienteId = cu.ClienteId
GROUP BY cl.ClienteId, cl.Nombre, cu.Moneda
ORDER BY SaldoTotal DESC;
-- Resultado: 13 filas. Primero Rosa Castillo DOP 190,000.00 y Carmen Peña DOP 183,000.00 (175,000 + 8,000).
-- OJO: no se suman pesos con dólares; por eso Moneda va en el GROUP BY (Ana Martínez sale dos veces).
-- Toda columna del SELECT que no está dentro de SUM/COUNT/... tiene que estar en el GROUP BY.

-- 6. HAVING: clientes con más de una cuenta.
SELECT  cl.Nombre, COUNT(*) AS Cuentas
FROM    dbo.Cuentas  AS cu
JOIN    dbo.Clientes AS cl ON cl.ClienteId = cu.ClienteId
GROUP BY cl.ClienteId, cl.Nombre
HAVING  COUNT(*) > 1
ORDER BY Cuentas DESC;
-- Resultado: Ana Martínez 3, Carmen Peña 2, María Gómez 2.
-- WHERE filtra filas ANTES de agrupar; HAVING filtra grupos DESPUÉS de agrupar (puede usar COUNT, SUM...).

-- 7. Total depositado por mes (solo depósitos, sin transferencias).
SELECT  DATEFROMPARTS(YEAR(Fecha), MONTH(Fecha), 1) AS Mes,
        COUNT(*)   AS Depositos,
        SUM(Monto) AS TotalDepositado
FROM    dbo.Transacciones
WHERE   Tipo = 'DEPOSITO'
  AND   Fecha >= '2026-01-01' AND Fecha < '2026-04-01'   -- rango abierto: usa el índice y no pierde el último día
GROUP BY DATEFROMPARTS(YEAR(Fecha), MONTH(Fecha), 1)
ORDER BY Mes;
-- Resultado: 2026-01-01 | 14 | 542,000.00 ; 2026-02-01 | 6 | 135,000.00 ; 2026-03-01 | 4 | 86,500.00.
-- OJO: mezcla pesos y dólares (cuentas 3 y 9). En un reporte real se agrupa también por Moneda.

-- 8. Sucursales cuyo saldo total en pesos pasa de 100,000.
SELECT  s.Nombre AS Sucursal, COUNT(*) AS Cuentas, SUM(cu.Saldo) AS SaldoTotal
FROM    dbo.Cuentas    AS cu
JOIN    dbo.Sucursales AS s ON s.SucursalId = cu.SucursalId
WHERE   cu.Moneda = 'DOP'
GROUP BY s.SucursalId, s.Nombre
HAVING  SUM(cu.Saldo) > 100000
ORDER BY SaldoTotal DESC;
-- Resultado: Sede Central | 6 | 474,500.00. Santiago (60,500), La Romana (29,000) y Bávaro (23,500) no llegan.

-- 9. Resumen de movimientos por tipo: cantidad, total, promedio, mínimo y máximo.
SELECT  Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total, AVG(Monto) AS Promedio, MIN(Monto) AS Minimo, MAX(Monto) AS Maximo
FROM    dbo.Transacciones
GROUP BY Tipo
ORDER BY Total DESC;
-- Resultado: DEPOSITO 24 movimientos (763,500.00), RETIRO 12 (171,000.00) y 5 de cada tipo de transferencia (89,000.00).


/* =====================================================================================================
   Subconsultas
   ===================================================================================================== */

-- 10. Subconsulta escalar: cuentas en pesos con saldo mayor que el promedio de las cuentas en pesos.
SELECT  NumeroCuenta, Saldo
FROM    dbo.Cuentas
WHERE   Moneda = 'DOP'
  AND   Saldo > (SELECT AVG(Saldo) FROM dbo.Cuentas WHERE Moneda = 'DOP')
ORDER BY Saldo DESC;
-- Resultado: 1000000011 (190,000), 1000000005 (175,000) y 1000000002 (67,500). El promedio es 45,192.31.

-- 11. NOT EXISTS: clientes con al menos una cuenta que nunca han hecho un retiro.
SELECT  cl.ClienteId, cl.Nombre
FROM    dbo.Clientes AS cl
WHERE   EXISTS (SELECT 1 FROM dbo.Cuentas AS cu WHERE cu.ClienteId = cl.ClienteId)
  AND   NOT EXISTS (
            SELECT 1
            FROM   dbo.Transacciones AS t
            JOIN   dbo.Cuentas       AS cu ON cu.CuentaId = t.CuentaId
            WHERE  cu.ClienteId = cl.ClienteId
              AND  t.Tipo = 'RETIRO')
ORDER BY cl.ClienteId;
-- Resultado: 8 Juan Pérez, 9 Yolanda Núñez y 11 Ana María Martínez (estos dos últimos no tienen movimientos).
-- OJO: usa NOT EXISTS y no NOT IN. Si la subconsulta de un NOT IN devuelve un solo NULL, el NOT IN no devuelve
-- ninguna fila (x NOT IN (1, NULL) nunca es verdadero).

-- 12. Subconsulta correlacionada: el último movimiento de cada cuenta.
SELECT  cu.NumeroCuenta, t.Fecha, t.Tipo, t.Monto
FROM    dbo.Cuentas       AS cu
JOIN    dbo.Transacciones AS t ON t.CuentaId = cu.CuentaId
WHERE   t.Fecha = (SELECT MAX(t2.Fecha) FROM dbo.Transacciones AS t2 WHERE t2.CuentaId = cu.CuentaId)
ORDER BY cu.NumeroCuenta;
-- Resultado: 13 filas (las cuentas 13 y 14 no tienen movimientos). La 1000000004 sale una vez: su último movimiento
-- es el retiro del 2026-03-04. Si dos movimientos empataran en la fecha máxima, saldrían los dos.
-- "Correlacionada" = la subconsulta usa una columna de la consulta de afuera (cu.CuentaId) y se evalúa por cada fila.

-- 13. IN con subconsulta: cuentas de clientes registrados en Santiago.
SELECT  NumeroCuenta, Saldo
FROM    dbo.Cuentas
WHERE   ClienteId IN (SELECT ClienteId FROM dbo.Clientes WHERE Provincia = N'Santiago')
ORDER BY NumeroCuenta;
-- Resultado: 1000000004, 1000000008, 1000000009 y 1000000012. Esta misma consulta con EXISTS o con JOIN da el
-- mismo resultado y casi siempre el mismo plan; el JOIN puede repetir filas si la tabla unida tiene varias coincidencias.


/* =====================================================================================================
   CTE (Common Table Expression)
   ===================================================================================================== */

-- 14. CTE: segmentar clientes según su saldo total en pesos.
WITH SaldoPorCliente AS (
    SELECT  ClienteId, SUM(Saldo) AS SaldoTotal
    FROM    dbo.Cuentas
    WHERE   Moneda = 'DOP'
    GROUP BY ClienteId
)
SELECT  cl.Nombre, s.SaldoTotal,
        CASE WHEN s.SaldoTotal >= 150000 THEN 'PREMIUM'
             WHEN s.SaldoTotal >= 20000  THEN 'ESTANDAR'
             ELSE 'BASICO' END AS Segmento
FROM    SaldoPorCliente AS s
JOIN    dbo.Clientes    AS cl ON cl.ClienteId = s.ClienteId
ORDER BY s.SaldoTotal DESC;
-- Resultado: 11 filas. PREMIUM: Rosa Castillo (190,000) y Carmen Peña (183,000); ESTANDAR: Ana Martínez (101,500),
-- José Fernández, Luis Rodríguez; BASICO: los demás. El CTE es como una vista que vive solo en esta consulta.

-- 15. CTE recursivo: organigrama completo a partir del gerente, con el nivel y el camino.
WITH Organigrama AS (
    -- Ancla: el que no tiene supervisor.
    SELECT  EmpleadoId, Nombre, SupervisorId, 0 AS Nivel, CAST(Nombre AS NVARCHAR(500)) AS Camino
    FROM    dbo.Empleados
    WHERE   SupervisorId IS NULL
    UNION ALL
    -- Parte recursiva: los empleados cuyo supervisor ya está en el resultado.
    SELECT  e.EmpleadoId, e.Nombre, e.SupervisorId, o.Nivel + 1, CAST(o.Camino + N' > ' + e.Nombre AS NVARCHAR(500))
    FROM    dbo.Empleados AS e
    JOIN    Organigrama   AS o ON o.EmpleadoId = e.SupervisorId
)
SELECT  REPLICATE(N'    ', Nivel) + Nombre AS Empleado, Nivel, Camino
FROM    Organigrama
ORDER BY Camino
OPTION (MAXRECURSION 100);   -- tope de niveles (100 es el valor por defecto; 0 = sin límite)
-- Resultado: 10 filas en 4 niveles. Nivel 3: Sofía Guzmán (Carlos > Laura > Patricia > Sofía) y Elena Batista.
-- OJO: el CAST del ancla y de la parte recursiva tiene que dar el mismo tipo; si no: "Types don't match between
-- the anchor and the recursive part".


/* =====================================================================================================
   Funciones de ventana (OVER): calculan sobre un grupo de filas SIN colapsarlas como hace GROUP BY
   ===================================================================================================== */

-- 16. ROW_NUMBER vs RANK vs DENSE_RANK con salarios repetidos.
SELECT  Nombre, Salario,
        ROW_NUMBER() OVER (ORDER BY Salario DESC) AS RowNumber,  -- 1,2,3,4,5,6...  siempre distinto
        RANK()       OVER (ORDER BY Salario DESC) AS Rank_,      -- 1,2,3,4,4,6...  empata y salta
        DENSE_RANK() OVER (ORDER BY Salario DESC) AS DenseRank   -- 1,2,3,4,4,5...  empata y no salta
FROM    dbo.Empleados
ORDER BY Salario DESC, Nombre;
-- Resultado: Patricia Reyes y Andrés Vargas (120,000) tienen RANK 4 y 4; el siguiente (Felipe, 110,000) tiene
-- RANK 6 y DENSE_RANK 5. OJO: con empates, ROW_NUMBER elige el orden al azar si no agregas un desempate.

-- 17. SUM OVER: saldo acumulado (corrido) de una cuenta, movimiento por movimiento.
SELECT  t.Fecha, t.Tipo, t.Monto,
        SUM(CASE WHEN t.Tipo IN ('DEPOSITO', 'TRANSFERENCIA_RECIBIDA') THEN t.Monto ELSE -t.Monto END)
            OVER (ORDER BY t.Fecha, t.TransaccionId ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS SaldoAcumulado
FROM    dbo.Transacciones AS t
WHERE   t.CuentaId = 1
ORDER BY t.Fecha, t.TransaccionId;
-- Resultado: 50,000 → 45,000 → 35,000 → 47,000 → 39,000 → 34,000 (el último coincide con Cuentas.Saldo).
-- OJO: ROWS en vez del RANGE por defecto: más rápido y no suma de golpe las filas con la misma fecha.

-- 18. SUM OVER (PARTITION BY): qué porcentaje del dinero en pesos de cada cliente está en cada cuenta.
SELECT  cl.Nombre, cu.NumeroCuenta, cu.Saldo,
        SUM(cu.Saldo) OVER (PARTITION BY cu.ClienteId) AS TotalCliente,
        CAST(100.0 * cu.Saldo / NULLIF(SUM(cu.Saldo) OVER (PARTITION BY cu.ClienteId), 0) AS DECIMAL(5,2)) AS Porcentaje
FROM    dbo.Cuentas  AS cu
JOIN    dbo.Clientes AS cl ON cl.ClienteId = cu.ClienteId
WHERE   cu.Moneda = 'DOP'
ORDER BY cl.Nombre, cu.NumeroCuenta;
-- Resultado: Ana Martínez 1000000001 = 33.50 % y 1000000002 = 66.50 % de 101,500. Ana María Martínez da NULL:
-- su total es 0 y NULLIF evita el error "Divide by zero encountered".

-- 19. LAG: cuántos días pasaron desde el movimiento anterior de la misma cuenta.
SELECT  CuentaId, Fecha, Tipo, Monto,
        LAG(Fecha) OVER (PARTITION BY CuentaId ORDER BY Fecha, TransaccionId) AS FechaAnterior,
        DATEDIFF(DAY, LAG(Fecha) OVER (PARTITION BY CuentaId ORDER BY Fecha, TransaccionId), Fecha) AS DiasDesdeAnterior
FROM    dbo.Transacciones
WHERE   CuentaId IN (1, 11)
ORDER BY CuentaId, Fecha, TransaccionId;
-- Resultado: el primer movimiento de cada cuenta tiene NULL (no hay anterior). LEAD hace lo mismo con el siguiente.

-- 20. Total por mes y diferencia con el mes anterior (agrupar y después LAG sobre el resultado agrupado).
WITH PorMes AS (
    SELECT  DATEFROMPARTS(YEAR(Fecha), MONTH(Fecha), 1) AS Mes, SUM(Monto) AS Depositado
    FROM    dbo.Transacciones
    WHERE   Tipo = 'DEPOSITO'
    GROUP BY DATEFROMPARTS(YEAR(Fecha), MONTH(Fecha), 1)
)
SELECT  Mes, Depositado,
        Depositado - LAG(Depositado) OVER (ORDER BY Mes) AS DiferenciaVsMesAnterior
FROM    PorMes
ORDER BY Mes;
-- Resultado: enero 542,000 (NULL), febrero 135,000 (-407,000), marzo 86,500 (-48,500).

-- 21. Promedio móvil de 3 movimientos (el actual y los 2 anteriores) de la cuenta 11.
SELECT  Fecha, Tipo, Monto,
        AVG(Monto) OVER (ORDER BY Fecha, TransaccionId ROWS BETWEEN 2 PRECEDING AND CURRENT ROW) AS PromedioMovil3
FROM    dbo.Transacciones
WHERE   CuentaId = 11
ORDER BY Fecha, TransaccionId;
-- Resultado: 6 filas; la tercera promedia 250,000, 40,000 y 35,000 = 108,333.33.


/* =====================================================================================================
   Top N por grupo
   ===================================================================================================== */

-- 22. Las 2 transacciones más grandes de cada cuenta (ROW_NUMBER con PARTITION BY dentro de un CTE).
WITH Ranking AS (
    SELECT  CuentaId, TransaccionId, Fecha, Tipo, Monto,
            ROW_NUMBER() OVER (PARTITION BY CuentaId ORDER BY Monto DESC, Fecha) AS Posicion
    FROM    dbo.Transacciones
)
SELECT  CuentaId, Posicion, Fecha, Tipo, Monto
FROM    Ranking
WHERE   Posicion <= 2
ORDER BY CuentaId, Posicion;
-- Resultado: 25 filas: 2 por cada cuenta con movimientos y 1 para la cuenta 6, que tiene un solo movimiento.
-- Cuenta 11: 250,000 y 75,000.
-- OJO: el filtro Posicion <= 2 no puede ir en el WHERE del mismo SELECT (la ventana se calcula después del WHERE);
-- por eso va en un CTE o subconsulta. Con ROW_NUMBER los empates se cortan; con DENSE_RANK salen todos.

-- 23. Top 3 clientes con más saldo en pesos (incluyendo empates en el tercer lugar).
SELECT  TOP (3) WITH TIES cl.Nombre, SUM(cu.Saldo) AS SaldoTotal
FROM    dbo.Cuentas  AS cu
JOIN    dbo.Clientes AS cl ON cl.ClienteId = cu.ClienteId
WHERE   cu.Moneda = 'DOP'
GROUP BY cl.ClienteId, cl.Nombre
ORDER BY SaldoTotal DESC;
-- Resultado: Rosa Castillo 190,000; Carmen Peña 183,000; Ana Martínez 101,500. WITH TIES agrega a quien empate
-- con el tercero (exige ORDER BY).


/* =====================================================================================================
   Duplicados
   ===================================================================================================== */

-- 24. Encontrar transacciones duplicadas: misma cuenta, tipo, monto y fecha.
SELECT  CuentaId, Tipo, Monto, Fecha, COUNT(*) AS Veces
FROM    dbo.Transacciones
GROUP BY CuentaId, Tipo, Monto, Fecha
HAVING  COUNT(*) > 1;
-- Resultado: 4 | DEPOSITO | 3,000.00 | 2026-01-28 10:00 | 2.

-- 25. Clientes con el mismo email (posible cliente registrado dos veces).
SELECT  Email, COUNT(*) AS Veces, STRING_AGG(CONCAT(ClienteId, ' ', Nombre), ', ') AS Clientes
FROM    dbo.Clientes
WHERE   Email IS NOT NULL
GROUP BY Email
HAVING  COUNT(*) > 1;
-- Resultado: ana.martinez@correo.com | 2 | 1 Ana Martínez, 11 Ana María Martínez. (STRING_AGG: SQL Server 2017+.)

-- 26. Borrar los duplicados dejando una sola fila (la de menor Id). Va dentro de una transacción con ROLLBACK
--     para poder correrlo sin dañar los datos del ejercicio; en la vida real sería COMMIT.
BEGIN TRAN;

    WITH Numeradas AS (
        SELECT  TransaccionId,
                ROW_NUMBER() OVER (PARTITION BY CuentaId, Tipo, Monto, Fecha ORDER BY TransaccionId) AS Copia
        FROM    dbo.Transacciones
    )
    DELETE FROM Numeradas WHERE Copia > 1;   -- borrar desde el CTE borra en la tabla de verdad

    SELECT @@ROWCOUNT AS FilasBorradas;      -- Resultado: 1

ROLLBACK;   -- CAMBIA AQUÍ: COMMIT para que el borrado quede.
-- OJO: después de limpiar, un índice UNIQUE (o una clave de idempotencia) evita que el duplicado vuelva a entrar.


/* =====================================================================================================
   Segundo salario más alto (y el N-ésimo)
   ===================================================================================================== */

-- 27. Forma clásica con MAX: el máximo de los que son menores que el máximo.
SELECT  MAX(Salario) AS SegundoSalario
FROM    dbo.Empleados
WHERE   Salario < (SELECT MAX(Salario) FROM dbo.Empleados);
-- Resultado: 180,000.00. Solo sirve para el segundo; para el tercero ya no.

-- 28. Con DENSE_RANK: sirve para cualquier N y devuelve a todos los que empatan.
DECLARE @N INT = 4;   -- CAMBIA AQUÍ: 2 = segundo, 3 = tercero...
WITH Ranking AS (
    SELECT  Nombre, Salario, DENSE_RANK() OVER (ORDER BY Salario DESC) AS Puesto
    FROM    dbo.Empleados
)
SELECT  Nombre, Salario
FROM    Ranking
WHERE   Puesto = @N;
-- Resultado con @N = 4: Andrés Vargas y Patricia Reyes, los dos con 120,000.00.
-- OJO: con RANK el puesto 5 no existiría (salta del 4 al 6), por eso aquí va DENSE_RANK.

-- 29. Segundo salario más alto POR DEPARTAMENTO.
WITH Ranking AS (
    SELECT  Departamento, Nombre, Salario,
            DENSE_RANK() OVER (PARTITION BY Departamento ORDER BY Salario DESC) AS Puesto
    FROM    dbo.Empleados
)
SELECT  Departamento, Nombre, Salario
FROM    Ranking
WHERE   Puesto = 2
ORDER BY Departamento, Nombre;
-- Resultado: Negocios - Gabriela Ortiz 70,000; Operaciones - Daniel Cabrera 95,000;
-- Tecnología - Andrés Vargas y Patricia Reyes 120,000. Gerencia no sale: tiene una sola persona.
-- Otra forma del segundo general: SELECT DISTINCT Salario ... ORDER BY Salario DESC OFFSET 1 ROW FETCH NEXT 1 ROW ONLY.


/* =====================================================================================================
   Extras que también salen en pruebas
   ===================================================================================================== */

-- 30. Paginación: página 2 de 5 movimientos, del más reciente al más antiguo.
DECLARE @Pagina INT = 2, @TamanoPagina INT = 5;
SELECT  TransaccionId, CuentaId, Fecha, Tipo, Monto
FROM    dbo.Transacciones
ORDER BY Fecha DESC, TransaccionId DESC          -- OJO: OFFSET exige ORDER BY, y conviene que sea único (desempate por Id)
OFFSET (@Pagina - 1) * @TamanoPagina ROWS
FETCH NEXT @TamanoPagina ROWS ONLY;
-- Resultado: 5 filas, del depósito del 2026-03-15 (Id 41) al depósito del 2026-03-05 (Id 37).

-- 31. Reporte en columnas (pivote con CASE): depósitos de cada cuenta por mes.
SELECT  CuentaId,
        SUM(CASE WHEN MONTH(Fecha) = 1 THEN Monto ELSE 0 END) AS Enero,
        SUM(CASE WHEN MONTH(Fecha) = 2 THEN Monto ELSE 0 END) AS Febrero,
        SUM(CASE WHEN MONTH(Fecha) = 3 THEN Monto ELSE 0 END) AS Marzo,
        SUM(Monto)                                            AS Total
FROM    dbo.Transacciones
WHERE   Tipo = 'DEPOSITO' AND Fecha >= '2026-01-01' AND Fecha < '2026-04-01'
GROUP BY CuentaId
ORDER BY CuentaId;
-- Resultado: 13 filas. Cuenta 5: 120,000 | 60,000 | 60,000 | 240,000. Lo mismo se puede escribir con PIVOT,
-- pero el CASE es más fácil de leer, de modificar y funciona igual en Oracle.

-- 32. Manejo de NULL: clientes sin email y cómo mostrarlos.
SELECT  Nombre,
        ISNULL(Email, N'(sin email)')                  AS ConIsNull,     -- SQL Server; en Oracle: NVL
        COALESCE(Email, N'(sin email)')                AS ConCoalesce,   -- estándar ANSI, acepta varios valores
        CASE WHEN Email IS NULL THEN 1 ELSE 0 END      AS SinEmail
FROM    dbo.Clientes
WHERE   Email IS NULL;                                                  -- OJO: Email = NULL nunca es verdadero
-- Resultado: Pedro Almonte.
