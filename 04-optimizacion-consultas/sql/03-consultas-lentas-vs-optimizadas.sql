-- PARA USAR ESTE ARCHIVO
-- Qué hace: 11 casos de consulta lenta vs optimizada sobre BancoOptimizacion. Cada caso trae: la lenta, por qué es
--           lenta, el índice o la reescritura, y la optimizada, medidas con SET STATISTICS IO, TIME ON.
-- Dónde va: sql/. Córrelo después de 01 y 02. Se puede repetir: el PASO 0 borra los índices que crea este script.
-- Depende de: BancoOptimizacion con datos (02-generar-datos.sql).
-- Correr: sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/03-consultas-lentas-vs-optimizadas.sql
--         o en SSMS: Ctrl+M (incluir plan real), F5, y mira las pestañas Messages y Execution plan.
--
-- CÓMO LEER LOS MENSAJES
--   STATISTICS IO   -> "Table 'Transacciones'. Scan count 1, logical reads 14492, physical reads 0, ..."
--                      logical reads = páginas de 8 KB leídas de memoria. ES LA MÉTRICA PRINCIPAL: casi no cambia entre
--                      corridas ni entre máquinas. physical/read-ahead reads = páginas traídas de disco (dependen de la caché).
--   STATISTICS TIME -> "CPU time = 94 ms, elapsed time = 95 ms." CPU = trabajo del servidor; elapsed = lo que esperó el
--                      cliente. Varía entre corridas: fíjate en el orden de magnitud, no en el número exacto.
--   Cada consulta va precedida de un PRINT '=== CASO N - LENTA/OPTIMIZADA ===' para ubicarla en los mensajes.

USE BancoOptimizacion;
GO
SET NOCOUNT ON;

-- PASO 0: dejar las tablas como las creó el 01 (sin índices útiles) para que el antes/después sea justo.
DROP INDEX IF EXISTS IX_Clientes_Documento ON dbo.Clientes;
DROP INDEX IF EXISTS IX_Clientes_Nombre ON dbo.Clientes;
DROP INDEX IF EXISTS IX_Cuentas_NumeroCuenta ON dbo.Cuentas;
DROP INDEX IF EXISTS IX_Cuentas_ClienteId ON dbo.Cuentas;
DROP INDEX IF EXISTS IX_Transacciones_CuentaId_Fecha ON dbo.Transacciones;
DROP INDEX IF EXISTS IX_Transacciones_Fecha ON dbo.Transacciones;
DROP INDEX IF EXISTS IX_Transacciones_CuentaDestinoId ON dbo.Transacciones;
ALTER TABLE dbo.Transacciones DROP CONSTRAINT IF EXISTS PK_Transacciones;
GO

-- OJO: se activa DESPUÉS del PASO 0 para no ensuciar los mensajes. En SSMS queda activo para toda la pestaña.
SET STATISTICS IO, TIME ON;
GO

-- =====================================================================================================================
-- CASO 1: índice CLUSTERED. Buscar una transacción por Id en una tabla sin PRIMARY KEY (heap)
-- =====================================================================================================================
-- Por qué es lenta: Transacciones es un heap (sin índice clustered). Para encontrar UNA fila lee las ~14,500 páginas.
-- PLAN lenta: Table Scan.
PRINT '=== CASO 1 - LENTA: buscar por Id en un heap ===';
SELECT TransaccionId, CuentaId, Tipo, Monto, Fecha
FROM dbo.Transacciones
WHERE TransaccionId = 500000;

-- Arreglo: PRIMARY KEY CLUSTERED. La tabla queda ordenada físicamente por TransaccionId (solo hay UN clustered por tabla).
-- OJO: la clave clustered ideal es corta, única, que no cambia y creciente (IDENTITY). Un GUID con NEWID() como clustered
-- fragmenta la tabla; si necesitas GUID usa NEWSEQUENTIALID() o déjalo como índice nonclustered.
ALTER TABLE dbo.Transacciones ADD CONSTRAINT PK_Transacciones PRIMARY KEY CLUSTERED (TransaccionId);

PRINT '=== CASO 1 - OPTIMIZADA: misma consulta con PK clustered ===';
SELECT TransaccionId, CuentaId, Tipo, Monto, Fecha
FROM dbo.Transacciones
WHERE TransaccionId = 500000;
-- PLAN optimizada: Clustered Index Seek. Lee solo la altura del árbol B (3 páginas).
GO

-- =====================================================================================================================
-- CASO 2: índice NONCLUSTERED. Buscar un cliente por cédula
-- =====================================================================================================================
-- Por qué es lenta: no hay índice en Documento -> recorre los 50,000 clientes. PLAN lenta: Clustered Index Scan.
PRINT '=== CASO 2 - LENTA: cliente por cédula sin índice ===';
SELECT ClienteId, Nombre, Email
FROM dbo.Clientes
WHERE Documento = '00100012345';

-- UNIQUE además protege la regla de negocio (no se repite la cédula) y le dice al optimizador que sale 1 fila.
CREATE UNIQUE NONCLUSTERED INDEX IX_Clientes_Documento ON dbo.Clientes (Documento);

PRINT '=== CASO 2 - OPTIMIZADA: con índice en Documento ===';
SELECT ClienteId, Nombre, Email
FROM dbo.Clientes
WHERE Documento = '00100012345';
-- PLAN optimizada: Index Seek + Key Lookup (va al clustered por Nombre y Email, que no están en el índice).
-- Un Key Lookup para 1 fila está bien. Para miles de filas sale caro: ver CASO 4 (INCLUDE).
GO

-- =====================================================================================================================
-- CASO 3: índice COMPUESTO. Extracto de una cuenta desde una fecha
-- =====================================================================================================================
-- Por qué es lenta: no hay índice en CuentaId -> recorre el millón de transacciones y además ordena.
-- PLAN lenta: Clustered Index Scan + Sort.
PRINT '=== CASO 3 - LENTA: extracto de una cuenta sin índice ===';
SELECT TransaccionId, Fecha, Tipo, Monto, Descripcion
FROM dbo.Transacciones
WHERE CuentaId = 67890 AND Fecha >= '2026-01-01'
ORDER BY Fecha DESC;

-- Orden de columnas: primero la de IGUALDAD (CuentaId), después la de RANGO u ORDER BY (Fecha).
-- OJO: (Fecha, CuentaId) no sirve igual: el rango de Fecha va primero y obliga a recorrer todas esas fechas.
-- OJO: este índice sirve para WHERE CuentaId = X sola (es la primera columna) pero NO para WHERE Fecha = X sola.
-- Además es el índice de la FK Transacciones.CuentaId (SQL Server no lo crea solo).
CREATE NONCLUSTERED INDEX IX_Transacciones_CuentaId_Fecha ON dbo.Transacciones (CuentaId, Fecha);

PRINT '=== CASO 3 - OPTIMIZADA: con índice (CuentaId, Fecha) ===';
SELECT TransaccionId, Fecha, Tipo, Monto, Descripcion
FROM dbo.Transacciones
WHERE CuentaId = 67890 AND Fecha >= '2026-01-01'
ORDER BY Fecha DESC;
-- PLAN optimizada: Index Seek + Key Lookup de pocas filas, y SIN Sort: el índice ya entrega las filas ordenadas por Fecha.
GO

-- =====================================================================================================================
-- CASO 4: índice con INCLUDE (índice cubriente). Resumen del mes por tipo de transacción
-- =====================================================================================================================
-- Por qué es lenta: no hay índice en Fecha -> recorre el millón de filas para quedarse con un mes (~42,500).
PRINT '=== CASO 4 - LENTA: resumen del mes sin índice en Fecha ===';
SELECT Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-01' AND Fecha < '2026-02-01'
GROUP BY Tipo;

-- Primer intento: índice solo en Fecha.
CREATE NONCLUSTERED INDEX IX_Transacciones_Fecha ON dbo.Transacciones (Fecha);

PRINT '=== CASO 4 - LENTA: con índice en Fecha SIN INCLUDE (el optimizador lo ignora) ===';
SELECT Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-01' AND Fecha < '2026-02-01'
GROUP BY Tipo;
-- Por qué sigue lenta: el índice solo tiene Fecha (+ TransaccionId). Para Tipo y Monto necesitaría ~42,500 Key Lookups
-- (~3 lecturas cada uno = ~127,000 lecturas): sale más barato recorrer la tabla, así que IGNORA el índice.
-- A ese punto de quiebre se le llama "tipping point" y llega con pocos miles de filas.

-- Arreglo: INCLUDE copia esas columnas en el nivel hoja del índice y la consulta ya no toca la tabla.
-- OJO: las columnas del INCLUDE no sirven para buscar ni ordenar, solo evitan el Key Lookup. Incluye solo lo necesario:
-- cada columna extra ocupa espacio y hace más lentos los INSERT/UPDATE.
CREATE NONCLUSTERED INDEX IX_Transacciones_Fecha ON dbo.Transacciones (Fecha)
    INCLUDE (CuentaId, Tipo, Monto)
    WITH (DROP_EXISTING = ON);

PRINT '=== CASO 4 - OPTIMIZADA: índice en Fecha con INCLUDE (CuentaId, Tipo, Monto) ===';
SELECT Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-01' AND Fecha < '2026-02-01'
GROUP BY Tipo;
-- PLAN optimizada: Index Seek en IX_Transacciones_Fecha y nada más (sin Key Lookup).
GO

-- =====================================================================================================================
-- CASO 5: consultas NO SARGables (funciones sobre la columna)
-- =====================================================================================================================
-- Por qué es lenta: YEAR() y MONTH() se calculan para CADA fila, así que no puede buscar en el índice de Fecha.
-- PLAN lenta: Index Scan de TODO IX_Transacciones_Fecha (el millón de entradas) en vez de Index Seek.
PRINT '=== CASO 5 - LENTA: YEAR()/MONTH() sobre la columna ===';
SELECT Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total
FROM dbo.Transacciones
WHERE YEAR(Fecha) = 2026 AND MONTH(Fecha) = 1
GROUP BY Tipo;

-- Regla: la columna va SOLA a un lado del operador; las funciones se pasan al valor.
PRINT '=== CASO 5 - OPTIMIZADA: rango sobre la columna limpia ===';
SELECT Tipo, COUNT(*) AS Cantidad, SUM(Monto) AS Total
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-01' AND Fecha < '2026-02-01'
GROUP BY Tipo;

-- Otro clásico: LEFT() en vez de LIKE con prefijo.
PRINT '=== CASO 5b - LENTA: LEFT(Documento, 8) ===';
SELECT COUNT(*) AS Clientes
FROM dbo.Clientes
WHERE LEFT(Documento, 8) = '00100012';

PRINT '=== CASO 5b - OPTIMIZADA: Documento LIKE ''00100012%'' ===';
SELECT COUNT(*) AS Clientes
FROM dbo.Clientes
WHERE Documento LIKE '00100012%';
-- Más reescrituras para copiar:
--   CONVERT(date, Fecha) = '2026-01-15'      -> Fecha >= '2026-01-15' AND Fecha < '2026-01-16'
--   DATEDIFF(DAY, Fecha, GETDATE()) <= 30    -> Fecha >= DATEADD(DAY, -30, GETDATE())
--   ISNULL(Email, '') = ''                   -> (Email IS NULL OR Email = '')
--   Monto * 1.18 > 1000                      -> Monto > 1000 / 1.18
--   Nombre LIKE '%Pérez%'                    -> no hay arreglo con un índice normal (comodín al inicio): Full-Text Search
GO

-- =====================================================================================================================
-- CASO 6: NO SARGable por CONVERSIÓN IMPLÍCITA (el tipo del valor no coincide con el de la columna)
-- =====================================================================================================================
CREATE UNIQUE NONCLUSTERED INDEX IX_Cuentas_NumeroCuenta ON dbo.Cuentas (NumeroCuenta);

-- Por qué es lenta: NumeroCuenta es VARCHAR y el valor es INT. INT gana en precedencia de tipos, así que SQL Server
-- convierte LA COLUMNA en cada fila (CONVERT_IMPLICIT) y ya no puede buscar en el índice.
-- PLAN lenta: Clustered Index Scan con CONVERT_IMPLICIT(int, NumeroCuenta) y triángulo amarillo en el SELECT.
PRINT '=== CASO 6 - LENTA: número sin comillas contra columna VARCHAR ===';
SELECT CuentaId, ClienteId, Saldo
FROM dbo.Cuentas
WHERE NumeroCuenta = 1000067890;

-- Lo mismo pasa desde .NET: AddWithValue("@Numero", "1000067890") manda NVARCHAR, y con collation SQL (la de LocalDB)
-- convertir la columna VARCHAR a NVARCHAR también obliga a un Scan. PLAN: Index Scan + CONVERT_IMPLICIT(nvarchar...).
PRINT '=== CASO 6 - LENTA: parámetro NVARCHAR (lo que manda AddWithValue) contra columna VARCHAR ===';
DECLARE @NumeroNvarchar NVARCHAR(4000) = N'1000067890';
SELECT CuentaId, ClienteId, Saldo
FROM dbo.Cuentas
WHERE NumeroCuenta = @NumeroNvarchar;

PRINT '=== CASO 6 - OPTIMIZADA: valor del mismo tipo que la columna ===';
DECLARE @Numero VARCHAR(10) = '1000067890';
SELECT CuentaId, ClienteId, Saldo
FROM dbo.Cuentas
WHERE NumeroCuenta = @Numero;
-- PLAN optimizada: Index Seek + Key Lookup, sin advertencias.
-- En ADO.NET: cmd.Parameters.Add("@Numero", SqlDbType.VarChar, 10).Value = numero;   (no AddWithValue)
-- En Dapper:  new { Numero = new DbString { Value = numero, IsAnsi = true, Length = 10 } }
-- En EF Core: modelBuilder.Entity<Cuenta>().Property(c => c.NumeroCuenta).IsUnicode(false).HasMaxLength(10);
GO

-- =====================================================================================================================
-- CASO 7: SELECT * en vez de las columnas necesarias
-- =====================================================================================================================
-- Por qué es lenta: pide TODAS las columnas (Descripcion, CuentaDestinoId...) que no están en IX_Transacciones_Fecha,
-- así que por cada fila hace un Key Lookup a la tabla. Además manda más bytes por la red y la app se rompe si cambian
-- las columnas. PLAN lenta: Index Seek + Key Lookup (Nested Loops) con una flecha por cada fila.
PRINT '=== CASO 7 - LENTA: SELECT * ===';
SELECT *
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-15T09:00:00' AND Fecha < '2026-01-15T12:00:00';

PRINT '=== CASO 7 - OPTIMIZADA: solo las columnas que usa la pantalla ===';
SELECT TransaccionId, CuentaId, Fecha, Tipo, Monto
FROM dbo.Transacciones
WHERE Fecha >= '2026-01-15T09:00:00' AND Fecha < '2026-01-15T12:00:00';
-- PLAN optimizada: solo Index Seek. El índice del CASO 4 "cubre" estas columnas
-- (TransaccionId viene gratis: todo índice nonclustered lleva la clave del clustered).
GO

-- =====================================================================================================================
-- CASO 8: CURSOR reemplazado por un UPDATE por conjuntos. Aplicar el interés mensual a las cuentas de ahorro
-- Regla: 0.50% si el saldo es >= 100,000; 0.25% si es menor. Las cuentas CORRIENTE no ganan interés.
-- =====================================================================================================================
-- OJO: con un cursor, STATISTICS IO/TIME imprime un mensaje por CADA vuelta (60,000 mensajes). Aquí se apaga y se mide
-- con SYSDATETIME() y con las lecturas de sys.dm_exec_requests (necesita permiso VIEW SERVER STATE; en LocalDB lo tienes).
SET STATISTICS IO, TIME OFF;

DECLARE @Inicio DATETIME2, @LecturasInicio BIGINT, @LecturasFin BIGINT;
DECLARE @CuentaId INT, @Saldo DECIMAL(18,2);

-- Por qué es lenta: procesa fila por fila. 60,000 vueltas = 60,000 FETCH + 60,000 UPDATE, cada uno con su propio
-- plan, sus bloqueos y su escritura en el log. SQL Server está hecho para trabajar con conjuntos, no con bucles.
PRINT '=== CASO 8 - LENTA: cursor fila por fila ===';
BEGIN TRAN;   -- OJO: transacción + ROLLBACK solo para poder repetir el demo sin cambiar los saldos.
SELECT @Inicio = SYSDATETIME(), @LecturasInicio = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;

DECLARE cuentasAhorro CURSOR LOCAL FAST_FORWARD FOR
    SELECT CuentaId, Saldo FROM dbo.Cuentas WHERE Tipo = 'AHORRO';
OPEN cuentasAhorro;
FETCH NEXT FROM cuentasAhorro INTO @CuentaId, @Saldo;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF @Saldo >= 100000
        UPDATE dbo.Cuentas SET Saldo = Saldo + ROUND(Saldo * 0.0050, 2) WHERE CuentaId = @CuentaId;
    ELSE
        UPDATE dbo.Cuentas SET Saldo = Saldo + ROUND(Saldo * 0.0025, 2) WHERE CuentaId = @CuentaId;

    FETCH NEXT FROM cuentasAhorro INTO @CuentaId, @Saldo;
END
CLOSE cuentasAhorro;
DEALLOCATE cuentasAhorro;

SELECT @LecturasFin = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
PRINT CONCAT('Cursor: ', DATEDIFF(MILLISECOND, @Inicio, SYSDATETIME()), ' ms, ',
             @LecturasFin - @LecturasInicio, ' lecturas lógicas');
SELECT SUM(Saldo) AS TotalAhorroDespuesDelCursor FROM dbo.Cuentas WHERE Tipo = 'AHORRO';
ROLLBACK;

-- Arreglo: el IF de cada vuelta se vuelve un CASE dentro de UN solo UPDATE.
PRINT '=== CASO 8 - OPTIMIZADA: un solo UPDATE por conjuntos ===';
BEGIN TRAN;
SELECT @Inicio = SYSDATETIME(), @LecturasInicio = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;

UPDATE dbo.Cuentas
SET Saldo = Saldo + ROUND(Saldo * CASE WHEN Saldo >= 100000 THEN 0.0050 ELSE 0.0025 END, 2)
WHERE Tipo = 'AHORRO';

SELECT @LecturasFin = logical_reads FROM sys.dm_exec_requests WHERE session_id = @@SPID;
PRINT CONCAT('UPDATE por conjuntos: ', DATEDIFF(MILLISECOND, @Inicio, SYSDATETIME()), ' ms, ',
             @LecturasFin - @LecturasInicio, ' lecturas lógicas');
SELECT SUM(Saldo) AS TotalAhorroDespuesDelUpdate FROM dbo.Cuentas WHERE Tipo = 'AHORRO';   -- mismo total que el cursor
ROLLBACK;     -- en la vida real: COMMIT

SET STATISTICS IO, TIME ON;
GO

-- =====================================================================================================================
-- CASO 9: OR vs UNION. Buscar por cédula O por número de cuenta (un solo cuadro de búsqueda en la pantalla)
-- =====================================================================================================================
-- Índice para la FK Cuentas.ClienteId: lo necesitan los JOIN Clientes-Cuentas. SQL Server no lo crea solo.
CREATE NONCLUSTERED INDEX IX_Cuentas_ClienteId ON dbo.Cuentas (ClienteId);

-- Por qué es lenta: ningún índice resuelve "esta columna de una tabla O aquella de la otra". SQL Server une TODOS los
-- clientes con TODAS las cuentas y después filtra. PLAN lenta: dos Scans + Hash Match, flechas gruesas.
PRINT '=== CASO 9 - LENTA: OR entre columnas de dos tablas ===';
SELECT c.ClienteId, c.Nombre, cu.NumeroCuenta, cu.Saldo
FROM dbo.Clientes c
JOIN dbo.Cuentas cu ON cu.ClienteId = c.ClienteId
WHERE c.Documento = '00100012345' OR cu.NumeroCuenta = '1000067890';

-- Arreglo: dos consultas que SÍ usan su índice, unidas con UNION.
PRINT '=== CASO 9 - OPTIMIZADA: UNION de dos búsquedas con índice ===';
SELECT c.ClienteId, c.Nombre, cu.NumeroCuenta, cu.Saldo
FROM dbo.Clientes c
JOIN dbo.Cuentas cu ON cu.ClienteId = c.ClienteId
WHERE c.Documento = '00100012345'
UNION
SELECT c.ClienteId, c.Nombre, cu.NumeroCuenta, cu.Saldo
FROM dbo.Clientes c
JOIN dbo.Cuentas cu ON cu.ClienteId = c.ClienteId
WHERE cu.NumeroCuenta = '1000067890';
-- PLAN optimizada: solo Index Seeks + Concatenation + Sort (Distinct). UNION quita duplicados (igual que el OR);
-- si las dos partes nunca repiten filas, UNION ALL se ahorra ese Sort.
-- OJO: si el OR es sobre dos columnas de UNA misma tabla y las dos tienen índice, SQL Server a veces ya hace dos Seeks
-- él solo (index union). Mira el plan antes de reescribir.
GO

-- =====================================================================================================================
-- CASO 10: EXISTS vs IN vs JOIN. Clientes con alguna transacción >= 49,990 en enero 2026 (alerta de montos altos)
-- =====================================================================================================================
PRINT '=== CASO 10 - JOIN + DISTINCT ===';
SELECT DISTINCT c.ClienteId, c.Nombre
FROM dbo.Clientes c
JOIN dbo.Cuentas cu ON cu.ClienteId = c.ClienteId
JOIN dbo.Transacciones t ON t.CuentaId = cu.CuentaId
WHERE t.Fecha >= '2026-01-01' AND t.Fecha < '2026-02-01' AND t.Monto >= 49990;

PRINT '=== CASO 10 - IN ===';
SELECT c.ClienteId, c.Nombre
FROM dbo.Clientes c
WHERE c.ClienteId IN (SELECT cu.ClienteId
                      FROM dbo.Cuentas cu
                      JOIN dbo.Transacciones t ON t.CuentaId = cu.CuentaId
                      WHERE t.Fecha >= '2026-01-01' AND t.Fecha < '2026-02-01' AND t.Monto >= 49990);

PRINT '=== CASO 10 - EXISTS ===';
SELECT c.ClienteId, c.Nombre
FROM dbo.Clientes c
WHERE EXISTS (SELECT 1
              FROM dbo.Cuentas cu
              JOIN dbo.Transacciones t ON t.CuentaId = cu.CuentaId
              WHERE cu.ClienteId = c.ClienteId
                AND t.Fecha >= '2026-01-01' AND t.Fecha < '2026-02-01' AND t.Monto >= 49990);
-- Resultado medido: IN y EXISTS dan EXACTAMENTE el mismo plan, y aquí el JOIN + DISTINCT cuesta lo mismo (311 lecturas
-- los tres). La diferencia del JOIN: primero une (repite el cliente por cada transacción) y al final quita duplicados
-- (Stream Aggregate); con muchas coincidencias por cliente eso pesa. Usa EXISTS para "tiene al menos uno" y JOIN
-- cuando necesitas columnas de la otra tabla.

-- Donde SÍ cambia todo: NOT IN contra una columna que admite NULL.
-- Por qué está mal: x NOT IN (1, 2, NULL) es x <> 1 AND x <> 2 AND x <> NULL, y x <> NULL nunca es TRUE -> 0 filas.
PRINT '=== CASO 10b - INCORRECTA: NOT IN con una columna que tiene NULL ===';
SELECT COUNT(*) AS CuentasSinTransferenciasRecibidas
FROM dbo.Cuentas cu
WHERE cu.CuentaId NOT IN (SELECT t.CuentaDestinoId FROM dbo.Transacciones t);
-- PLAN: además del Anti Semi Join agrega una rama (Nested Loops + Top) que, por cada cuenta, busca si hay algún NULL.

PRINT '=== CASO 10b - CORRECTA: NOT EXISTS (sin índice en CuentaDestinoId) ===';
SELECT COUNT(*) AS CuentasSinTransferenciasRecibidas
FROM dbo.Cuentas cu
WHERE NOT EXISTS (SELECT 1 FROM dbo.Transacciones t WHERE t.CuentaDestinoId = cu.CuentaId);
-- NOT EXISTS da el resultado correcto (50,000), pero sin índice recorre la tabla completa. PLAN: Hash Match (Anti Semi Join).

-- Índice para la FK CuentaDestinoId: es angosto (una columna), así que leerlo entero cuesta mucho menos que la tabla.
-- OJO: probé un índice FILTRADO (WHERE CuentaDestinoId IS NOT NULL) y el optimizador hizo 100,000 seeks (~319,000
-- lecturas): un índice "más chico" no siempre gana. Mide antes de decidir.
CREATE NONCLUSTERED INDEX IX_Transacciones_CuentaDestinoId ON dbo.Transacciones (CuentaDestinoId);

PRINT '=== CASO 10b - OPTIMIZADA: NOT EXISTS + índice en CuentaDestinoId ===';
SELECT COUNT(*) AS CuentasSinTransferenciasRecibidas
FROM dbo.Cuentas cu
WHERE NOT EXISTS (SELECT 1 FROM dbo.Transacciones t WHERE t.CuentaDestinoId = cu.CuentaId);
-- PLAN optimizada: Merge Join (Anti Semi Join) entre el clustered de Cuentas y el índice nuevo, los dos ya ordenados.
GO

-- =====================================================================================================================
-- CASO 11: paginación con OFFSET / FETCH. Pantalla de clientes ordenada por nombre, 20 por página
-- =====================================================================================================================
DECLARE @Pagina INT = 50, @TamanoPagina INT = 20;

-- Por qué es lenta: OFFSET/FETCH sin un índice que siga el ORDER BY igual tiene que leer y ORDENAR los 50,000
-- clientes para entregar 20. PLAN lenta: Clustered Index Scan + Sort + Top.
PRINT '=== CASO 11 - LENTA: OFFSET/FETCH sin índice para el ORDER BY ===';
SELECT ClienteId, Nombre, Documento, Ciudad
FROM dbo.Clientes
ORDER BY Nombre, ClienteId
OFFSET (@Pagina - 1) * @TamanoPagina ROWS FETCH NEXT @TamanoPagina ROWS ONLY;

-- OJO: el ORDER BY es obligatorio con OFFSET y debe ser único (ClienteId desempata); si no, una fila puede salir en
-- dos páginas o en ninguna. El índice sigue exactamente ese orden.
CREATE NONCLUSTERED INDEX IX_Clientes_Nombre ON dbo.Clientes (Nombre, ClienteId) INCLUDE (Documento, Ciudad);

PRINT '=== CASO 11 - OPTIMIZADA: OFFSET/FETCH con índice (Nombre, ClienteId) ===';
SELECT ClienteId, Nombre, Documento, Ciudad
FROM dbo.Clientes
ORDER BY Nombre, ClienteId
OFFSET (@Pagina - 1) * @TamanoPagina ROWS FETCH NEXT @TamanoPagina ROWS ONLY;
-- PLAN optimizada: Index Scan ordenado que se detiene en la fila 1,000 + Top. Sin Sort.
-- El total para el paginador va aparte: SELECT COUNT(*) FROM dbo.Clientes;

-- OFFSET lee y descarta todas las filas anteriores: la página 2,400 lee ~48,000 filas para devolver 20.
SET @Pagina = 2400;
PRINT '=== CASO 11b - LENTA: página profunda con OFFSET ===';
SELECT ClienteId, Nombre, Documento, Ciudad
FROM dbo.Clientes
ORDER BY Nombre, ClienteId
OFFSET (@Pagina - 1) * @TamanoPagina ROWS FETCH NEXT @TamanoPagina ROWS ONLY;

-- Arreglo para páginas profundas o scroll infinito: paginación por clave (keyset). La app guarda el Nombre y el
-- ClienteId de la ÚLTIMA fila mostrada y pide "los 20 que siguen". Aquí se sacan sin medir, solo para el demo.
DECLARE @UltimoNombre NVARCHAR(100), @UltimoId INT;
SET STATISTICS IO, TIME OFF;
SELECT @UltimoNombre = Nombre, @UltimoId = ClienteId
FROM dbo.Clientes
ORDER BY Nombre, ClienteId
OFFSET (@Pagina - 1) * @TamanoPagina - 1 ROWS FETCH NEXT 1 ROWS ONLY;
SET STATISTICS IO, TIME ON;

PRINT '=== CASO 11b - OPTIMIZADA: paginación por clave (keyset) ===';
SELECT TOP (@TamanoPagina) ClienteId, Nombre, Documento, Ciudad
FROM dbo.Clientes
WHERE Nombre >= @UltimoNombre
  AND (Nombre > @UltimoNombre OR ClienteId > @UltimoId)
ORDER BY Nombre, ClienteId;
-- PLAN optimizada: Index Seek directo a la última fila vista + Top. Cuesta lo mismo en la página 1 que en la 2,400.
-- OJO: con keyset no se puede saltar a "la página 37"; sirve para "siguiente/anterior" y scroll infinito.
GO

SET STATISTICS IO, TIME OFF;
PRINT 'Listo. Siguiente: 04-indices.sql (sugerencias de índices faltantes, uso de índices y consultas más caras).';
GO
