/* PARA USAR ESTE ARCHIVO
   Qué hace: carga datos de ejemplo, genera la tabla de amortización con un procedimiento (sistema francés),
             registra pagos y corre consultas que prueban el diseño: saldo por préstamo, cartera vencida por
             rango de días, garantes y cobertura de garantías. Al final provoca a propósito los errores que
             las restricciones deben impedir.
   Depende de: 03-crear-tablas.sql (las tablas tienen que estar vacías; 03 las vuelve a crear).
   Fecha de corte de las consultas: 2026-12-03 (fija para que los resultados no cambien con el tiempo). */

SET QUOTED_IDENTIFIER ON;   -- ver la nota de 03-crear-tablas.sql (índices filtrados)
SET ANSI_NULLS ON;
GO
USE DisenoPrestamos;
GO
SET NOCOUNT ON;

-- PASO 1: catálogos y personas.
INSERT dbo.Provincias (ProvinciaId, Nombre) VALUES (1, N'Distrito Nacional'), (2, N'Santiago'), (3, N'Santo Domingo');

INSERT dbo.Municipios (ProvinciaId, Nombre) VALUES
(1, N'Santo Domingo de Guzmán'),        -- 1
(2, N'Santiago de los Caballeros'),     -- 2
(3, N'Santo Domingo Este');             -- 3

INSERT dbo.Sucursales (Nombre, MunicipioId) VALUES (N'Sede Central', 1), (N'Santiago Centro', 2);

INSERT dbo.Oficiales (Nombre, Email, SucursalId) VALUES
(N'Laura Jiménez', N'laura.jimenez@entidad.example', 2),   -- 1
(N'Ramón Herrera', N'ramon.herrera@entidad.example', 1);   -- 2

INSERT dbo.ProductosPrestamo (Codigo, Nombre, TasaAnualMinima, TasaAnualMaxima, PlazoMaximoMeses, MontoMaximo, RequiereGarantia) VALUES
('PERS', N'Personal',    12.00, 24.00,  60,  1000000.00, 0),   -- 1
('VEHI', N'Vehículo',    12.00, 18.00,  72,  5000000.00, 1),   -- 2
('HIPO', N'Hipotecario',  9.00, 14.00, 360, 20000000.00, 1);   -- 3

INSERT dbo.Clientes (Cedula, Nombres, Apellidos, FechaNacimiento, Email, MunicipioId, Direccion, IngresoMensual) VALUES
('00100000001', N'Ana',    N'Martínez',  '1990-04-12', N'ana.martinez@correo.com',   2, N'Calle del Sol 10',      85000.00),  -- 1
('00100000002', N'Luis',   N'Rodríguez', '1985-09-30', NULL,                         2, N'Av. Estrella Sadhalá 5', 60000.00),  -- 2
('00100000003', N'Carmen', N'Peña',      '1978-01-22', N'carmen.pena@correo.com',    3, N'Av. España 120',        150000.00),  -- 3
('00100000004', N'José',   N'Fernández', '1982-06-15', N'jose.fernandez@correo.com', 1, N'Calle El Conde 45',     95000.00);  -- 4

INSERT dbo.TelefonosCliente (ClienteId, Numero, Tipo, EsPrincipal) VALUES
(1, '809-555-0101', 'MOVIL', 1),
(1, '829-555-0102', 'TRABAJO', 0),
(3, '809-555-0301', 'MOVIL', 1);

-- PASO 2: préstamos. PR-0003 todavía está en solicitud (no tiene cuotas).
INSERT dbo.Prestamos (NumeroPrestamo, ClienteId, ProductoId, OficialId, SucursalId, Monto, TasaAnual, PlazoMeses,
                      FechaSolicitud, FechaAprobacion, FechaDesembolso, Estado) VALUES
('PR-0001', 1, 1, 1, 2, 100000.00, 12.00, 12, '2026-01-05', '2026-01-07', '2026-01-10', 'DESEMBOLSADO'),
('PR-0002', 3, 2, 2, 1, 850000.00, 14.50, 60, '2026-02-01', '2026-02-10', '2026-02-15', 'DESEMBOLSADO'),
('PR-0003', 1, 1, 1, 2,  40000.00, 18.00, 12, '2026-11-28', NULL,         NULL,         'SOLICITADO');

INSERT dbo.PrestamoGarantes (PrestamoId, ClienteId) VALUES (2, 1), (2, 4);   -- Ana y José garantizan a Carmen

INSERT dbo.Garantias (PrestamoId, Tipo, Descripcion, ValorTasado, FechaTasacion) VALUES
(2, 'VEHICULO', N'Toyota Corolla 2024, placa A000000', 1200000.00, '2026-02-05');
GO

-- PASO 3: procedimiento que genera la tabla de amortización (cuota fija, sistema francés).
-- Cuota = Monto * i / (1 - (1 + i)^-n), con i = tasa anual / 12 / 100. Interés de cada mes = saldo * i.
CREATE OR ALTER PROCEDURE dbo.sp_GenerarCuotas
    @PrestamoId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- OJO: el CAST de la tasa hace falta. TasaAnual es DECIMAL(5,2) y "TasaAnual / 1200" deja solo 7 decimales
    --      (14.50 % da 0.0120833) por las reglas de escala de la división de DECIMAL: la cuota de PR-0002 saldría
    --      19,999.02 en vez de 19,999.04. Con el CAST queda 0.0120833333.
    DECLARE @Monto DECIMAL(18,2), @TasaMensual DECIMAL(19,10), @Plazo SMALLINT, @Desembolso DATE;
    SELECT  @Monto = Monto, @TasaMensual = CAST(TasaAnual AS DECIMAL(19,10)) / 1200, @Plazo = PlazoMeses, @Desembolso = FechaDesembolso
    FROM    dbo.Prestamos
    WHERE   PrestamoId = @PrestamoId AND Estado = 'DESEMBOLSADO';

    IF @Monto IS NULL
        THROW 50010, N'El préstamo no existe o no está desembolsado.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Cuotas WHERE PrestamoId = @PrestamoId)
        THROW 50011, N'El préstamo ya tiene cuotas.', 1;

    -- OJO: POWER con FLOAT y el resultado se redondea a centavos; el dinero en sí se guarda siempre en DECIMAL.
    DECLARE @Cuota DECIMAL(18,2) =
        ROUND(@Monto * @TasaMensual / (1 - POWER(CAST(1 + @TasaMensual AS FLOAT), -@Plazo)), 2);

    -- CTE recursivo: cada fila calcula la cuota siguiente a partir del saldo de la anterior.
    WITH Tabla AS (
        SELECT  CAST(1 AS SMALLINT) AS Numero,
                CAST(ROUND(@Monto * @TasaMensual, 2) AS DECIMAL(18,2)) AS Interes,
                CAST(@Monto AS DECIMAL(18,2)) AS SaldoInicial
        UNION ALL
        SELECT  CAST(Numero + 1 AS SMALLINT),
                CAST(ROUND((SaldoInicial - (@Cuota - Interes)) * @TasaMensual, 2) AS DECIMAL(18,2)),
                CAST(SaldoInicial - (@Cuota - Interes) AS DECIMAL(18,2))
        FROM    Tabla
        WHERE   Numero < @Plazo
    )
    INSERT dbo.Cuotas (PrestamoId, NumeroCuota, FechaVencimiento, Capital, Interes)
    SELECT  @PrestamoId,
            Numero,
            DATEADD(MONTH, Numero, @Desembolso),
            -- La última cuota paga exactamente lo que queda (absorbe los centavos del redondeo).
            CASE WHEN Numero = @Plazo THEN SaldoInicial ELSE @Cuota - Interes END,
            Interes
    FROM    Tabla
    OPTION (MAXRECURSION 360);
END;
GO

EXEC dbo.sp_GenerarCuotas @PrestamoId = 1;
EXEC dbo.sp_GenerarCuotas @PrestamoId = 2;

SELECT NumeroCuota, FechaVencimiento, Capital, Interes, MontoCuota
FROM   dbo.Cuotas WHERE PrestamoId = 1 ORDER BY NumeroCuota;
-- Resultado: 12 cuotas de 8,884.88 (la última 8,884.85 por el redondeo); la 1 = 7,884.88 de capital + 1,000.00 de interés.
-- La suma del capital da exactamente 100,000.00. Es el mismo caso del proyecto 28 (calculadora de préstamos).
GO

-- PASO 4: pagos. PR-0001: cuotas 1 a 9 pagadas a tiempo y un abono parcial a la 10.
--         PR-0002: cuotas 1 a 8 pagadas; la 9 venció el 2026-11-15 y no se ha pagado.
INSERT dbo.Pagos (PrestamoId, FechaPago, Monto, Canal, Referencia)
SELECT  PrestamoId, CAST(FechaVencimiento AS DATETIME2(0)), MontoCuota, 'TRANSFERENCIA',
        CONCAT('PR', PrestamoId, '-C', NumeroCuota)
FROM    dbo.Cuotas
WHERE   (PrestamoId = 1 AND NumeroCuota <= 9) OR (PrestamoId = 2 AND NumeroCuota <= 8);

INSERT dbo.PagoAplicaciones (PagoId, PrestamoId, NumeroCuota, MontoCapital, MontoInteres)
SELECT  p.PagoId, c.PrestamoId, c.NumeroCuota, c.Capital, c.Interes
FROM    dbo.Pagos  AS p
JOIN    dbo.Cuotas AS c ON p.Referencia = CONCAT('PR', c.PrestamoId, '-C', c.NumeroCuota);

UPDATE  c
SET     CapitalPagado = c.Capital, InteresPagado = c.Interes, Estado = 'PAGADA'
FROM    dbo.Cuotas AS c
WHERE   EXISTS (SELECT 1 FROM dbo.PagoAplicaciones AS a WHERE a.PrestamoId = c.PrestamoId AND a.NumeroCuota = c.NumeroCuota);

-- Abono parcial de 5,000 a la cuota 10 de PR-0001: primero el interés, el resto a capital.
DECLARE @PagoId BIGINT, @InteresC10 DECIMAL(18,2) = (SELECT Interes FROM dbo.Cuotas WHERE PrestamoId = 1 AND NumeroCuota = 10);
INSERT dbo.Pagos (PrestamoId, FechaPago, Monto, Canal, Referencia) VALUES (1, '2026-11-20 10:30', 5000.00, 'VENTANILLA', 'VEN-000123');
SET @PagoId = SCOPE_IDENTITY();   -- el Id que se acaba de generar en ESTA sesión y ESTE alcance
INSERT dbo.PagoAplicaciones (PagoId, PrestamoId, NumeroCuota, MontoCapital, MontoInteres)
VALUES (@PagoId, 1, 10, 5000.00 - @InteresC10, @InteresC10);
UPDATE dbo.Cuotas SET CapitalPagado = 5000.00 - @InteresC10, InteresPagado = @InteresC10, Estado = 'PARCIAL'
WHERE  PrestamoId = 1 AND NumeroCuota = 10;
GO

/* =====================================================================================================
   Consultas que prueban el diseño
   ===================================================================================================== */
DECLARE @FechaCorte DATE = '2026-12-03';   -- CAMBIA AQUÍ: en producción CAST(GETDATE() AS DATE)

-- 1. Cartera: cada préstamo con su cliente, producto, oficial y saldo pendiente de capital.
SELECT  p.NumeroPrestamo,
        CONCAT(c.Nombres, ' ', c.Apellidos)                 AS Cliente,
        pr.Nombre                                           AS Producto,
        o.Nombre                                            AS Oficial,
        p.Estado,
        p.Monto,
        -- Sin cuotas (todavía en solicitud) el saldo es 0: no se ha desembolsado nada.
        ISNULL(SUM(cu.Capital - cu.CapitalPagado), 0)      AS SaldoCapital
FROM    dbo.Prestamos         AS p
JOIN    dbo.Clientes          AS c  ON c.ClienteId = p.ClienteId
JOIN    dbo.ProductosPrestamo AS pr ON pr.ProductoId = p.ProductoId
JOIN    dbo.Oficiales         AS o  ON o.OficialId = p.OficialId
LEFT JOIN dbo.Cuotas          AS cu ON cu.PrestamoId = p.PrestamoId
GROUP BY p.NumeroPrestamo, c.Nombres, c.Apellidos, pr.Nombre, o.Nombre, p.Estado, p.Monto
ORDER BY p.NumeroPrestamo;
-- Resultado: PR-0001 saldo 21,391.57; PR-0002 saldo 768,802.21; PR-0003 SOLICITADO con saldo 0.

-- 2. Cuotas vencidas a la fecha de corte, con días de atraso y rango de mora (lo que pide cobros y el regulador).
SELECT  p.NumeroPrestamo,
        cu.NumeroCuota,
        cu.FechaVencimiento,
        DATEDIFF(DAY, cu.FechaVencimiento, @FechaCorte)                    AS DiasAtraso,
        (cu.Capital - cu.CapitalPagado) + (cu.Interes - cu.InteresPagado)  AS MontoPendiente,
        CASE WHEN DATEDIFF(DAY, cu.FechaVencimiento, @FechaCorte) <= 30 THEN '1-30'
             WHEN DATEDIFF(DAY, cu.FechaVencimiento, @FechaCorte) <= 60 THEN '31-60'
             WHEN DATEDIFF(DAY, cu.FechaVencimiento, @FechaCorte) <= 90 THEN '61-90'
             ELSE 'MAS DE 90' END                                          AS RangoMora
FROM    dbo.Cuotas    AS cu
JOIN    dbo.Prestamos AS p ON p.PrestamoId = cu.PrestamoId
WHERE   cu.Estado <> 'PAGADA'                 -- usa el índice filtrado IX_Cuotas_Pendientes
  AND   cu.FechaVencimiento < @FechaCorte
ORDER BY DiasAtraso DESC;
-- Resultado: PR-0001 cuota 10 (venció 2026-11-10, 23 días, pendiente 3,884.88 porque abonó 5,000)
--            y PR-0002 cuota 9 (venció 2026-11-15, 18 días, pendiente 19,999.04). Las dos en el rango 1-30.

-- 3. Garantes de cada préstamo y de qué préstamos es garante cada cliente.
SELECT  p.NumeroPrestamo, STRING_AGG(CONCAT(c.Nombres, ' ', c.Apellidos), ', ') AS Garantes
FROM    dbo.PrestamoGarantes AS g
JOIN    dbo.Prestamos        AS p ON p.PrestamoId = g.PrestamoId
JOIN    dbo.Clientes         AS c ON c.ClienteId = g.ClienteId
GROUP BY p.NumeroPrestamo;
-- Resultado: PR-0002 | Ana Martínez, José Fernández.

SELECT  CONCAT(c.Nombres, ' ', c.Apellidos) AS Cliente,
        SUM(CASE WHEN p.ClienteId = c.ClienteId THEN 1 ELSE 0 END) AS ComoDeudor,
        (SELECT COUNT(*) FROM dbo.PrestamoGarantes AS g WHERE g.ClienteId = c.ClienteId) AS ComoGarante
FROM    dbo.Clientes       AS c
LEFT JOIN dbo.Prestamos    AS p ON p.ClienteId = c.ClienteId
GROUP BY c.ClienteId, c.Nombres, c.Apellidos
ORDER BY c.ClienteId;
-- Resultado: Ana 2 y 1 (deudora y garante a la vez: por eso garantes y deudores están en la misma tabla),
--            Luis 0 y 0, Carmen 1 y 0, José 0 y 1.

-- 4. Cobertura de la garantía: valor tasado frente al saldo (LTV = saldo / valor de la garantía).
SELECT  p.NumeroPrestamo, g.Descripcion, g.ValorTasado,
        s.SaldoCapital,
        CAST(100.0 * s.SaldoCapital / g.ValorTasado AS DECIMAL(5,2)) AS LtvPorcentaje
FROM    dbo.Garantias AS g
JOIN    dbo.Prestamos AS p ON p.PrestamoId = g.PrestamoId
CROSS APPLY (SELECT SUM(Capital - CapitalPagado) AS SaldoCapital FROM dbo.Cuotas WHERE PrestamoId = p.PrestamoId) AS s;
-- Resultado: PR-0002 | Toyota Corolla 2024... | 1,200,000.00 | 768,802.21 | 64.07.
GO

/* =====================================================================================================
   Las restricciones en acción: cada intento debe fallar con el error indicado.
   ===================================================================================================== */
BEGIN TRY  -- pago del préstamo 1 aplicado a una cuota del préstamo 2
    INSERT dbo.PagoAplicaciones (PagoId, PrestamoId, NumeroCuota, MontoCapital) VALUES (1, 2, 9, 100);
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('1. FK compuesta: ', ERROR_MESSAGE()); END CATCH;
-- The INSERT statement conflicted with the FOREIGN KEY constraint "FK_PagoAplicaciones_Pagos".

BEGIN TRY  -- segundo teléfono principal para Ana
    INSERT dbo.TelefonosCliente (ClienteId, Numero, Tipo, EsPrincipal) VALUES (1, '849-555-0103', 'CASA', 1);
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('2. Índice filtrado único: ', ERROR_MESSAGE()); END CATCH;
-- Cannot insert duplicate key row in object 'dbo.TelefonosCliente' with unique index 'UX_TelefonosCliente_Principal'.

BEGIN TRY  -- desembolsado antes de aprobado
    UPDATE dbo.Prestamos SET FechaAprobacion = '2026-12-01', FechaDesembolso = '2026-11-30', Estado = 'DESEMBOLSADO'
    WHERE  NumeroPrestamo = 'PR-0003';
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('3. CHECK de fechas: ', ERROR_MESSAGE()); END CATCH;
-- The UPDATE statement conflicted with the CHECK constraint "CK_Prestamos_Fechas".

BEGIN TRY  -- pagar más capital del que tiene la cuota
    UPDATE dbo.Cuotas SET CapitalPagado = Capital + 1 WHERE PrestamoId = 2 AND NumeroCuota = 9;
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('4. CHECK de pagado: ', ERROR_MESSAGE()); END CATCH;
-- The UPDATE statement conflicted with the CHECK constraint "CK_Cuotas_Pagado".

BEGIN TRY  -- la misma referencia de pago dos veces
    INSERT dbo.Pagos (PrestamoId, FechaPago, Monto, Canal, Referencia) VALUES (1, '2026-12-01', 100, 'VENTANILLA', 'VEN-000123');
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('5. Referencia única: ', ERROR_MESSAGE()); END CATCH;
-- Cannot insert duplicate key row in object 'dbo.Pagos' with unique index 'UX_Pagos_Referencia'.

BEGIN TRY  -- borrar un cliente que tiene préstamos
    DELETE dbo.Clientes WHERE ClienteId = 3;
    PRINT 'NO falló (revisar)';
END TRY
BEGIN CATCH PRINT CONCAT('6. FK sin cascada: ', ERROR_MESSAGE()); END CATCH;
-- The DELETE statement conflicted with the REFERENCE constraint "FK_Prestamos_Clientes".
