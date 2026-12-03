-- PARA USAR ESTE ARCHIVO
-- Qué hace: las consultas de diagnóstico que se usan en la vida real para decidir índices:
--           (1) índices que SQL Server echa de menos, (2) qué índices se usan y cuáles solo estorban,
--           (3) las consultas más caras del caché, (4) fragmentación, y (5) los índices finales del demo, juntos e
--           idempotentes (si ya existen no hace nada) para copiarlos a otro proyecto.
-- Dónde va: sql/. Córrelo después del 03 (las DMV se llenan con las consultas que ya corrieron).
-- Depende de: BancoOptimizacion. Las vistas sys.dm_* piden permiso VIEW SERVER STATE (en LocalDB ya lo tienes).
-- Correr: sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/04-indices.sql

USE BancoOptimizacion;
GO
SET NOCOUNT ON;

-- PASO 1: índices faltantes. SQL Server anota aquí lo que le hubiera servido al compilar cada consulta lenta.
-- OJO: son sugerencias, no órdenes. No crea nombres buenos, no junta sugerencias parecidas, a veces pide INCLUDE de
-- media tabla y se borran al reiniciar la instancia o al crear un índice en esa tabla. Revisa antes de crear.
PRINT '=== PASO 1: índices faltantes que sugiere SQL Server ===';
SELECT TOP (20)
    CAST(s.avg_total_user_cost * s.avg_user_impact * (s.user_seeks + s.user_scans) AS DECIMAL(18, 0)) AS Impacto,
    s.user_seeks + s.user_scans AS VecesQueLoHabriaUsado,
    CAST(s.avg_user_impact AS DECIMAL(5, 1)) AS MejoraEstimadaPct,
    'CREATE NONCLUSTERED INDEX [IX_' + OBJECT_NAME(d.object_id, d.database_id) + '_'
        + REPLACE(REPLACE(REPLACE(ISNULL(d.equality_columns, '')
            + CASE WHEN d.equality_columns IS NOT NULL AND d.inequality_columns IS NOT NULL THEN ', ' ELSE '' END
            + ISNULL(d.inequality_columns, ''), '[', ''), ']', ''), ', ', '_')
        + '] ON ' + d.statement + ' ('
        + ISNULL(d.equality_columns, '')
        + CASE WHEN d.equality_columns IS NOT NULL AND d.inequality_columns IS NOT NULL THEN ', ' ELSE '' END
        + ISNULL(d.inequality_columns, '') + ')'
        + ISNULL(' INCLUDE (' + d.included_columns + ')', '') + ';' AS IndiceSugerido
FROM sys.dm_db_missing_index_details d
JOIN sys.dm_db_missing_index_groups g ON g.index_handle = d.index_handle
JOIN sys.dm_db_missing_index_group_stats s ON s.group_handle = g.index_group_handle
WHERE d.database_id = DB_ID()
ORDER BY Impacto DESC;
-- Orden de columnas al crear: primero las de igualdad (equality), después las de rango (inequality), y las de
-- included_columns van en INCLUDE. Es la misma regla del CASO 3 del script 03.

-- PASO 2: uso de los índices desde el último reinicio. Un índice con Escrituras altas y Seeks + Scans + Lookups = 0
-- solo cuesta: hace más lento cada INSERT/UPDATE/DELETE y no lo usa ninguna consulta. Candidato a borrar.
-- OJO: estas cifras se reinician con la instancia; mira un período representativo (fin de mes incluido) antes de borrar.
PRINT '=== PASO 2: uso de los índices (lecturas vs escrituras) ===';
SELECT
    OBJECT_NAME(i.object_id) AS Tabla,
    i.name AS Indice,
    i.type_desc AS Tipo,
    ISNULL(u.user_seeks, 0) AS Seeks,
    ISNULL(u.user_scans, 0) AS Scans,
    ISNULL(u.user_lookups, 0) AS Lookups,
    ISNULL(u.user_updates, 0) AS Escrituras
FROM sys.indexes i
LEFT JOIN sys.dm_db_index_usage_stats u
       ON u.object_id = i.object_id AND u.index_id = i.index_id AND u.database_id = DB_ID()
WHERE OBJECTPROPERTY(i.object_id, 'IsUserTable') = 1
  AND i.name IS NOT NULL
ORDER BY Tabla, Indice;

-- PASO 3: las 10 consultas que más páginas leyeron (desde que su plan está en caché). Así se encuentra qué optimizar
-- primero en un sistema que ya está en producción, sin adivinar.
PRINT '=== PASO 3: consultas más caras del caché (por lecturas lógicas) ===';
SELECT TOP (10)
    qs.execution_count AS Ejecuciones,
    qs.total_logical_reads / qs.execution_count AS LecturasPromedio,
    qs.total_worker_time / qs.execution_count / 1000 AS CpuPromedioMs,
    qs.total_elapsed_time / qs.execution_count / 1000 AS DuracionPromedioMs,
    LEFT(SUBSTRING(st.text, qs.statement_start_offset / 2 + 1,
         (CASE qs.statement_end_offset WHEN -1 THEN DATALENGTH(st.text) ELSE qs.statement_end_offset END
          - qs.statement_start_offset) / 2 + 1), 150) AS Consulta
    -- , qp.query_plan   -- descomenta esto y el CROSS APPLY de abajo: en SSMS el XML abre el plan gráfico con un clic
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
-- CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) qp
WHERE st.dbid = DB_ID()
ORDER BY qs.total_logical_reads DESC;
-- OJO: en SQL Server 2016+ también tienes Query Store (clic derecho en la base > Properties > Query Store), que guarda
-- el historial aunque se reinicie la instancia.

-- PASO 4: fragmentación. Regla práctica: < 10% no hagas nada; 10-30% ALTER INDEX ... REORGANIZE;
-- > 30% ALTER INDEX ... REBUILD. Con menos de ~1,000 páginas no vale la pena.
PRINT '=== PASO 4: fragmentación de índices ===';
SELECT
    OBJECT_NAME(ps.object_id) AS Tabla,
    i.name AS Indice,
    CAST(ps.avg_fragmentation_in_percent AS DECIMAL(5, 1)) AS FragmentacionPct,
    ps.page_count AS Paginas
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ps
JOIN sys.indexes i ON i.object_id = ps.object_id AND i.index_id = ps.index_id
WHERE ps.page_count > 100
ORDER BY FragmentacionPct DESC;
-- Ejemplos:  ALTER INDEX IX_Transacciones_Fecha ON dbo.Transacciones REORGANIZE;
--            ALTER INDEX ALL ON dbo.Transacciones REBUILD;
-- Si en el plan las filas estimadas no se parecen a las reales, actualiza estadísticas:
--            UPDATE STATISTICS dbo.Transacciones WITH FULLSCAN;
GO

-- PASO 5: índices finales del demo. Idempotentes: si ya existen (porque corriste el 03) no hacen nada.
-- CAMBIA AQUÍ: tablas y columnas por las de tu consulta. Regla: igualdad primero, rango/orden después, INCLUDE para
-- las columnas que solo se muestran. Y no más de 5-6 índices por tabla transaccional: cada uno se paga al escribir.
PRINT '=== PASO 5: índices finales del demo ===';
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Transacciones') AND type = 1)
    ALTER TABLE dbo.Transacciones ADD CONSTRAINT PK_Transacciones PRIMARY KEY CLUSTERED (TransaccionId);   -- CASO 1

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Clientes_Documento' AND object_id = OBJECT_ID(N'dbo.Clientes'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_Clientes_Documento ON dbo.Clientes (Documento);                    -- CASO 2

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transacciones_CuentaId_Fecha' AND object_id = OBJECT_ID(N'dbo.Transacciones'))
    CREATE NONCLUSTERED INDEX IX_Transacciones_CuentaId_Fecha ON dbo.Transacciones (CuentaId, Fecha);      -- CASO 3 y FK

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transacciones_Fecha' AND object_id = OBJECT_ID(N'dbo.Transacciones'))
    CREATE NONCLUSTERED INDEX IX_Transacciones_Fecha ON dbo.Transacciones (Fecha)
        INCLUDE (CuentaId, Tipo, Monto);                                                                    -- CASO 4, 5, 7

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Cuentas_NumeroCuenta' AND object_id = OBJECT_ID(N'dbo.Cuentas'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_Cuentas_NumeroCuenta ON dbo.Cuentas (NumeroCuenta);                -- CASO 6

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Cuentas_ClienteId' AND object_id = OBJECT_ID(N'dbo.Cuentas'))
    CREATE NONCLUSTERED INDEX IX_Cuentas_ClienteId ON dbo.Cuentas (ClienteId);                             -- CASO 9 y FK

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transacciones_CuentaDestinoId' AND object_id = OBJECT_ID(N'dbo.Transacciones'))
    CREATE NONCLUSTERED INDEX IX_Transacciones_CuentaDestinoId ON dbo.Transacciones (CuentaDestinoId);     -- CASO 10 y FK

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Clientes_Nombre' AND object_id = OBJECT_ID(N'dbo.Clientes'))
    CREATE NONCLUSTERED INDEX IX_Clientes_Nombre ON dbo.Clientes (Nombre, ClienteId)
        INCLUDE (Documento, Ciudad);                                                                        -- CASO 11

SELECT OBJECT_NAME(object_id) AS Tabla, name AS Indice, type_desc AS Tipo
FROM sys.indexes
WHERE OBJECTPROPERTY(object_id, 'IsUserTable') = 1 AND name IS NOT NULL
ORDER BY Tabla, Indice;
GO

-- PASO 6 (opcional): borrar la base del demo cuando termines (ocupa unos 300 MB).
-- USE master;
-- ALTER DATABASE BancoOptimizacion SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
-- DROP DATABASE BancoOptimizacion;
