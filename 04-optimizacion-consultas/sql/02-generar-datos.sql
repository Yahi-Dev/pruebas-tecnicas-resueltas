-- PARA USAR ESTE ARCHIVO
-- Qué hace: llena BancoOptimizacion con 50,000 clientes, 100,000 cuentas y 1,000,000 de transacciones SIN bucles:
--           todo es INSERT ... SELECT sobre una tabla de números (operación por conjuntos). Tarda unos segundos.
-- Dónde va: sql/. Córrelo después de 01-crear-base-y-tablas.sql (que deja las tablas vacías).
-- Depende de: las tablas del 01.
-- Correr: sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/02-generar-datos.sql

USE BancoOptimizacion;
GO
SET NOCOUNT ON;

-- OJO: todo va en un solo lote (sin GO) para que el THROW detenga el script completo si ya hay datos.
IF EXISTS (SELECT 1 FROM dbo.Clientes)
    THROW 50000, 'Ya hay datos. Corre primero 01-crear-base-y-tablas.sql para empezar de cero.', 1;

DECLARE @Inicio DATETIME2 = SYSDATETIME();

-- PASO 1: tabla de números 1..1,000,000 con CROSS JOIN de 10 dígitos (10^6 filas, cero bucles)
-- CAMBIA AQUÍ: quita o agrega un CROSS JOIN para tener 10^5 o 10^7 números.
CREATE TABLE #Numeros (n INT NOT NULL PRIMARY KEY);

WITH Digitos AS (SELECT d FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS v(d))
INSERT INTO #Numeros WITH (TABLOCK) (n)
SELECT 1 + a.d + 10 * b.d + 100 * c.d + 1000 * e.d + 10000 * f.d + 100000 * g.d
FROM Digitos a
CROSS JOIN Digitos b
CROSS JOIN Digitos c
CROSS JOIN Digitos e
CROSS JOIN Digitos f
CROSS JOIN Digitos g;

-- PASO 2: 50,000 clientes. Datos deterministas (salen de n), así cada corrida da los mismos números.
-- OJO: el ORDER BY n garantiza que el IDENTITY se asigne en ese orden: ClienteId = n, Documento = '001' + n con ceros.
INSERT INTO dbo.Clientes (Documento, Nombre, Email, Ciudad, FechaRegistro)
SELECT
    '001' + RIGHT('00000000' + CAST(n AS VARCHAR(8)), 8),
    CHOOSE(n % 10 + 1, N'Ana', N'Luis', N'María', N'José', N'Carmen', N'Pedro', N'Rosa', N'Juan', N'Laura', N'Miguel')
        + N' ' + CHOOSE(n / 10 % 10 + 1, N'Pérez', N'Gómez', N'Rodríguez', N'Martínez', N'Santos',
                                          N'Reyes', N'Díaz', N'Jiménez', N'Peña', N'Castillo')
        + N' ' + CHOOSE(n / 100 % 10 + 1, N'Almonte', N'Batista', N'Cruz', N'De la Rosa', N'Encarnación',
                                           N'Féliz', N'García', N'Hernández', N'Mejía', N'Núñez'),
    CASE WHEN n % 10 = 0 THEN NULL ELSE 'cliente' + CAST(n AS VARCHAR(10)) + '@correo.com.do' END,
    CHOOSE(n % 8 + 1, N'Santo Domingo', N'Santiago', N'La Romana', N'San Pedro de Macorís',
                      N'Puerto Plata', N'La Vega', N'San Francisco de Macorís', N'Higüey'),
    DATEADD(DAY, -(n % 3650), CAST('2026-11-30' AS DATETIME2(0)))
FROM #Numeros
WHERE n <= 50000
ORDER BY n;

-- PASO 3: 100,000 cuentas (CuentaId = n). Los clientes 49,001..50,000 quedan SIN cuentas (sirve para NOT EXISTS).
INSERT INTO dbo.Cuentas (ClienteId, NumeroCuenta, Tipo, Moneda, Saldo, FechaApertura)
SELECT
    (n - 1) % 49000 + 1,
    CAST(1000000000 + n AS VARCHAR(10)),
    CASE WHEN n % 5 < 3 THEN 'AHORRO' ELSE 'CORRIENTE' END,
    CASE WHEN n % 10 = 0 THEN 'USD' ELSE 'DOP' END,
    CAST(n * 7919 % 500000 AS DECIMAL(18,2)) + n % 100 / 100.0,
    DATEADD(DAY, -(n % 3000), CAST('2026-11-30' AS DATETIME2(0)))
FROM #Numeros
WHERE n <= 100000
ORDER BY n;

-- PASO 4: 1,000,000 de transacciones en orden cronológico (una cada 63 segundos desde 2024-12-01, ~2 años).
-- Cada cuenta recibe 10 transacciones repartidas en el tiempo. Solo las TRANSFERENCIA tienen CuentaDestinoId
-- (y solo hacia las cuentas 1..50,000), así que la columna tiene muchos NULL (sirve para NOT IN vs NOT EXISTS).
-- OJO: WITH (TABLOCK) sobre un heap con recovery SIMPLE = carga con registro mínimo (mucho más rápida).
INSERT INTO dbo.Transacciones WITH (TABLOCK) (CuentaId, CuentaDestinoId, Tipo, Monto, Fecha, Descripcion)
SELECT
    n * 7 % 100000 + 1,
    CASE WHEN n % 3 = 2 THEN n * 31 % 50000 + 1 END,
    CHOOSE(n % 3 + 1, 'DEPOSITO', 'RETIRO', 'TRANSFERENCIA'),
    CAST(CAST(n AS BIGINT) * 104729 % 5000000 / 100.0 + 1 AS DECIMAL(18,2)),
    DATEADD(SECOND, n * 63, CAST('2024-12-01' AS DATETIME2(0))),
    CASE n % 3
        WHEN 0 THEN N'Depósito en sucursal ' + CAST(n % 60 + 1 AS NVARCHAR(10))
        WHEN 1 THEN N'Retiro en cajero automático ' + CAST(n % 400 + 1 AS NVARCHAR(10))
        ELSE N'Transferencia a la cuenta ' + CAST(1000000000 + n * 31 % 50000 + 1 AS NVARCHAR(10))
    END
FROM #Numeros
ORDER BY n;

DROP TABLE #Numeros;

-- PASO 5: comprobar
SELECT 'Clientes' AS Tabla, COUNT(*) AS Filas FROM dbo.Clientes
UNION ALL SELECT 'Cuentas', COUNT(*) FROM dbo.Cuentas
UNION ALL SELECT 'Transacciones', COUNT(*) FROM dbo.Transacciones;

PRINT CONCAT('Datos generados en ', DATEDIFF(SECOND, @Inicio, SYSDATETIME()), ' s. Sigue con 03-consultas-lentas-vs-optimizadas.sql');
GO
