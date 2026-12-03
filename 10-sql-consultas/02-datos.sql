/* PARA USAR ESTE ARCHIVO
   Qué hace: carga datos de prueba chicos y conocidos para poder comprobar a mano cada resultado de 03-consultas.sql:
             4 sucursales, 12 clientes, 15 cuentas, 46 transacciones (enero a marzo 2026) y 10 empleados.
   Depende de: 01-esquema.sql (las tablas tienen que estar vacías; 01 las vuelve a crear).
   Casos a propósito: el cliente 10 no tiene cuentas, las cuentas 13 y 14 no tienen movimientos, la cuenta 4 tiene un
   depósito registrado dos veces (duplicado), los clientes 1 y 11 comparten email, el cliente 6 no tiene email y
   hay salarios repetidos (120,000; 95,000 y 70,000) para ver la diferencia entre ROW_NUMBER, RANK y DENSE_RANK. */

USE BancoSql;
GO
SET NOCOUNT ON;

INSERT dbo.Sucursales (Nombre, Provincia) VALUES
(N'Sede Central',    N'Distrito Nacional'),   -- 1
(N'Santiago Centro', N'Santiago'),            -- 2
(N'La Romana',       N'La Romana'),           -- 3
(N'Bávaro',          N'La Altagracia');       -- 4

-- Cédulas ficticias (11 dígitos).
INSERT dbo.Clientes (Cedula, Nombre, Email, Provincia, FechaRegistro) VALUES
('00100000001', N'Ana Martínez',       N'ana.martinez@correo.com',    N'Distrito Nacional', '2020-03-15'),  -- 1
('00100000002', N'Luis Rodríguez',     N'luis.rodriguez@correo.com',  N'Santiago',          '2021-07-01'),  -- 2
('00100000003', N'Carmen Peña',        N'carmen.pena@correo.com',     N'Distrito Nacional', '2019-11-20'),  -- 3
('00100000004', N'José Fernández',     N'jose.fernandez@correo.com',  N'La Romana',         '2022-02-10'),  -- 4
('00100000005', N'María Gómez',        N'maria.gomez@correo.com',     N'Santiago',          '2023-05-05'),  -- 5
('00100000006', N'Pedro Almonte',      NULL,                          N'La Altagracia',     '2024-01-12'),  -- 6 sin email
('00100000007', N'Rosa Castillo',      N'rosa.castillo@correo.com',   N'Distrito Nacional', '2018-08-30'),  -- 7
('00100000008', N'Juan Pérez',         N'juan.perez@correo.com',      N'Santiago',          '2025-06-18'),  -- 8
('00100000009', N'Yolanda Núñez',      N'yolanda.nunez@correo.com',   N'La Romana',         '2021-09-09'),  -- 9
('00100000010', N'Rafael Díaz',        N'rafael.diaz@correo.com',     N'Distrito Nacional', '2026-01-20'),  -- 10 sin cuentas
('00100000011', N'Ana María Martínez', N'ana.martinez@correo.com',    N'Distrito Nacional', '2023-10-10'),  -- 11 mismo email que el 1
('00100000012', N'Luisa Sánchez',      N'luisa.sanchez@correo.com',   N'La Altagracia',     '2026-02-14');  -- 12

-- El saldo se calcula al final a partir de las transacciones (así siempre cuadra).
INSERT dbo.Cuentas (NumeroCuenta, ClienteId, SucursalId, Tipo, Moneda, Estado, FechaApertura) VALUES
('1000000001',  1, 1, 'AHORRO',    'DOP', 'ACTIVA',   '2020-03-15'),  -- 1
('1000000002',  1, 1, 'CORRIENTE', 'DOP', 'ACTIVA',   '2021-01-10'),  -- 2
('1000000003',  1, 1, 'AHORRO',    'USD', 'ACTIVA',   '2022-06-01'),  -- 3
('1000000004',  2, 2, 'AHORRO',    'DOP', 'ACTIVA',   '2021-07-01'),  -- 4
('1000000005',  3, 1, 'CORRIENTE', 'DOP', 'ACTIVA',   '2019-11-20'),  -- 5
('1000000006',  3, 1, 'AHORRO',    'DOP', 'INACTIVA', '2019-11-20'),  -- 6
('1000000007',  4, 3, 'AHORRO',    'DOP', 'ACTIVA',   '2022-02-10'),  -- 7
('1000000008',  5, 2, 'AHORRO',    'DOP', 'ACTIVA',   '2023-05-05'),  -- 8
('1000000009',  5, 2, 'CORRIENTE', 'USD', 'ACTIVA',   '2024-03-01'),  -- 9
('1000000010',  6, 4, 'AHORRO',    'DOP', 'ACTIVA',   '2024-01-12'),  -- 10
('1000000011',  7, 1, 'CORRIENTE', 'DOP', 'ACTIVA',   '2018-08-30'),  -- 11
('1000000012',  8, 2, 'AHORRO',    'DOP', 'ACTIVA',   '2025-06-18'),  -- 12
('1000000013',  9, 3, 'AHORRO',    'DOP', 'CERRADA',  '2021-09-09'),  -- 13 sin movimientos
('1000000014', 11, 1, 'AHORRO',    'DOP', 'ACTIVA',   '2023-10-10'),  -- 14 sin movimientos
('1000000015', 12, 4, 'AHORRO',    'DOP', 'ACTIVA',   '2026-02-14');  -- 15

-- Referencias fijas de las 5 transferencias (cada una tiene dos filas: enviada y recibida).
DECLARE @A UNIQUEIDENTIFIER = 'AAAAAAAA-0000-0000-0000-000000000001',
        @B UNIQUEIDENTIFIER = 'BBBBBBBB-0000-0000-0000-000000000002',
        @C UNIQUEIDENTIFIER = 'CCCCCCCC-0000-0000-0000-000000000003',
        @D UNIQUEIDENTIFIER = 'DDDDDDDD-0000-0000-0000-000000000004',
        @E UNIQUEIDENTIFIER = 'EEEEEEEE-0000-0000-0000-000000000005';

INSERT dbo.Transacciones (CuentaId, Tipo, Monto, Fecha, Descripcion, Referencia) VALUES
-- Enero 2026
( 1, 'DEPOSITO',                50000.00, '2026-01-02 09:15', N'Depósito inicial',       NULL),
( 2, 'DEPOSITO',                30000.00, '2026-01-02 10:00', N'Depósito inicial',       NULL),
( 3, 'DEPOSITO',                 2500.00, '2026-01-03 11:30', N'Depósito en dólares',    NULL),
( 4, 'DEPOSITO',                15000.00, '2026-01-05 08:45', N'Depósito inicial',       NULL),
( 5, 'DEPOSITO',               120000.00, '2026-01-05 14:20', N'Depósito de nómina',     NULL),
( 6, 'DEPOSITO',                 8000.00, '2026-01-06 09:00', N'Depósito',               NULL),
( 7, 'DEPOSITO',                22000.00, '2026-01-08 16:10', N'Depósito inicial',       NULL),
( 8, 'DEPOSITO',                18000.00, '2026-01-09 12:00', N'Depósito inicial',       NULL),
( 9, 'DEPOSITO',                 4000.00, '2026-01-10 10:30', N'Depósito en dólares',    NULL),
(10, 'DEPOSITO',                 9500.00, '2026-01-12 15:45', N'Depósito inicial',       NULL),
(11, 'DEPOSITO',               250000.00, '2026-01-15 09:30', N'Venta de vehículo',      NULL),
(12, 'DEPOSITO',                 7000.00, '2026-01-20 11:00', N'Depósito inicial',       NULL),
( 1, 'RETIRO',                   5000.00, '2026-01-20 18:00', N'Cajero automático',      NULL),
( 1, 'TRANSFERENCIA_ENVIADA',   10000.00, '2026-01-22 09:00', N'Pago a Luis',            @A),
( 4, 'TRANSFERENCIA_RECIBIDA',  10000.00, '2026-01-22 09:00', N'Pago a Luis',            @A),
( 5, 'RETIRO',                  20000.00, '2026-01-25 13:00', N'Pago de alquiler',       NULL),
( 4, 'DEPOSITO',                 3000.00, '2026-01-28 10:00', N'Depósito en ventanilla', NULL),
( 4, 'DEPOSITO',                 3000.00, '2026-01-28 10:00', N'Depósito en ventanilla', NULL),  -- duplicado
(11, 'RETIRO',                  40000.00, '2026-01-30 12:00', N'Pago de tarjeta',        NULL),
-- Febrero 2026
( 1, 'DEPOSITO',                12000.00, '2026-02-01 09:00', N'Nómina',                 NULL),
( 2, 'RETIRO',                   7500.00, '2026-02-03 17:30', N'Pago de servicios',      NULL),
( 5, 'DEPOSITO',                60000.00, '2026-02-05 14:00', N'Depósito de nómina',     NULL),
( 7, 'RETIRO',                   2000.00, '2026-02-07 08:30', N'Cajero automático',      NULL),
( 8, 'DEPOSITO',                 5000.00, '2026-02-10 12:15', N'Depósito',               NULL),
(10, 'RETIRO',                   1500.00, '2026-02-11 19:00', N'Compra en comercio',     NULL),
(11, 'DEPOSITO',                35000.00, '2026-02-14 10:45', N'Depósito',               NULL),
(15, 'DEPOSITO',                20000.00, '2026-02-14 16:00', N'Depósito inicial',       NULL),
(12, 'DEPOSITO',                 3000.00, '2026-02-15 11:00', N'Depósito',               NULL),
( 3, 'RETIRO',                    300.00, '2026-02-18 09:20', N'Retiro en dólares',      NULL),
( 5, 'TRANSFERENCIA_ENVIADA',   45000.00, '2026-02-20 15:00', N'Pago de mercancía',      @B),
(11, 'TRANSFERENCIA_RECIBIDA',  45000.00, '2026-02-20 15:00', N'Pago de mercancía',      @B),
( 8, 'TRANSFERENCIA_ENVIADA',    4000.00, '2026-02-25 10:10', N'Préstamo a Juan',        @C),
(12, 'TRANSFERENCIA_RECIBIDA',   4000.00, '2026-02-25 10:10', N'Préstamo a Juan',        @C),
-- Marzo 2026
( 1, 'RETIRO',                   8000.00, '2026-03-01 18:30', N'Cajero automático',      NULL),
( 2, 'DEPOSITO',                15000.00, '2026-03-02 09:00', N'Depósito',               NULL),
( 4, 'RETIRO',                   6000.00, '2026-03-04 13:30', N'Pago de préstamo',       NULL),
( 5, 'DEPOSITO',                60000.00, '2026-03-05 14:00', N'Depósito de nómina',     NULL),
( 7, 'DEPOSITO',                 9000.00, '2026-03-08 10:00', N'Depósito',               NULL),
( 9, 'RETIRO',                   1200.00, '2026-03-10 11:30', N'Pago en dólares',        NULL),
(11, 'RETIRO',                  75000.00, '2026-03-12 12:00', N'Inicial de apartamento', NULL),
(12, 'DEPOSITO',                 2500.00, '2026-03-15 11:00', N'Depósito',               NULL),
(15, 'RETIRO',                   4500.00, '2026-03-18 17:45', N'Compra en comercio',     NULL),
(11, 'TRANSFERENCIA_ENVIADA',   25000.00, '2026-03-20 09:40', N'Pago de servicios',      @D),
( 2, 'TRANSFERENCIA_RECIBIDA',  25000.00, '2026-03-20 09:40', N'Pago de servicios',      @D),
( 1, 'TRANSFERENCIA_ENVIADA',    5000.00, '2026-03-25 16:00', N'Ahorro programado',      @E),
( 2, 'TRANSFERENCIA_RECIBIDA',   5000.00, '2026-03-25 16:00', N'Ahorro programado',      @E);

-- Saldo = depósitos y transferencias recibidas menos retiros y transferencias enviadas.
-- UPDATE con JOIN a una tabla derivada; LEFT JOIN para que las cuentas sin movimientos queden en 0.
UPDATE c
SET    Saldo = ISNULL(m.Neto, 0)
FROM   dbo.Cuentas AS c
LEFT JOIN (
    SELECT CuentaId,
           SUM(CASE WHEN Tipo IN ('DEPOSITO', 'TRANSFERENCIA_RECIBIDA') THEN Monto ELSE -Monto END) AS Neto
    FROM   dbo.Transacciones
    GROUP BY CuentaId
) AS m ON m.CuentaId = c.CuentaId;

-- Empleados: 1 es el gerente (sin supervisor). Árbol: 1 → (2, 3, 9) → (4, 5 de 2), (7 de 3), (10 de 9) → (6 de 4), (8 de 7).
INSERT dbo.Empleados (Nombre, Departamento, Salario, SupervisorId, SucursalId, FechaIngreso) VALUES
(N'Carlos Méndez',   N'Gerencia',    250000.00, NULL, 1, '2015-01-10'),  -- 1
(N'Laura Jiménez',   N'Tecnología',  180000.00,    1, 1, '2017-03-01'),  -- 2
(N'Ramón Herrera',   N'Operaciones', 150000.00,    1, 1, '2016-06-15'),  -- 3
(N'Patricia Reyes',  N'Tecnología',  120000.00,    2, 1, '2019-09-01'),  -- 4
(N'Andrés Vargas',   N'Tecnología',  120000.00,    2, 1, '2020-02-17'),  -- 5
(N'Sofía Guzmán',    N'Tecnología',   95000.00,    4, 1, '2022-05-09'),  -- 6
(N'Daniel Cabrera',  N'Operaciones',  95000.00,    3, 2, '2021-11-22'),  -- 7
(N'Elena Batista',   N'Operaciones',  70000.00,    7, 2, '2023-04-03'),  -- 8
(N'Felipe Rosario',  N'Negocios',    110000.00,    1, 3, '2018-08-13'),  -- 9
(N'Gabriela Ortiz',  N'Negocios',     70000.00,    9, 4, '2024-07-01');  -- 10
GO

SELECT 'Sucursales' AS Tabla, COUNT(*) AS Filas FROM dbo.Sucursales
UNION ALL SELECT 'Clientes', COUNT(*) FROM dbo.Clientes
UNION ALL SELECT 'Cuentas', COUNT(*) FROM dbo.Cuentas
UNION ALL SELECT 'Transacciones', COUNT(*) FROM dbo.Transacciones
UNION ALL SELECT 'Empleados', COUNT(*) FROM dbo.Empleados;
-- Resultado: 4, 12, 15, 46 y 10 filas.
