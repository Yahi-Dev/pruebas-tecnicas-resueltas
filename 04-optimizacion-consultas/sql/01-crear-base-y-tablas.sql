-- PARA USAR ESTE ARCHIVO
-- Qué hace: crea la base BancoOptimizacion con Clientes, Cuentas y Transacciones A PROPÓSITO sin índices útiles
--           (Transacciones ni siquiera tiene PRIMARY KEY: es un heap) para que las consultas del 03 se vean lentas.
-- Dónde va: sql/. Orden: 01 -> 02-generar-datos.sql -> 03-consultas-lentas-vs-optimizadas.sql -> 04-indices.sql
-- Depende de: nada. SQL Server 2016 o superior, o LocalDB.
-- Correr: sqlcmd -S "(localdb)\MSSQLLocalDB" -b -i sql/01-crear-base-y-tablas.sql

-- PASO 1: borrar la base si ya existe (así el demo siempre empieza de cero)
USE master;
GO
IF DB_ID(N'BancoOptimizacion') IS NOT NULL
BEGIN
    -- OJO: SINGLE_USER + ROLLBACK IMMEDIATE saca a cualquier conexión abierta (SSMS, la app). Si no, el DROP falla con
    -- 'Cannot drop database "BancoOptimizacion" because it is currently in use'.
    ALTER DATABASE BancoOptimizacion SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE BancoOptimizacion;
END
GO

-- PASO 2: crear la base
-- CAMBIA AQUÍ: el nombre de la base (y en los USE de los otros scripts) si lo reutilizas.
CREATE DATABASE BancoOptimizacion;
GO
-- OJO: tamaño inicial para que la carga de 1M de filas no pase el rato haciendo autogrowth.
ALTER DATABASE BancoOptimizacion MODIFY FILE (NAME = N'BancoOptimizacion', SIZE = 256MB, FILEGROWTH = 64MB);
ALTER DATABASE BancoOptimizacion MODIFY FILE (NAME = N'BancoOptimizacion_log', SIZE = 64MB, FILEGROWTH = 64MB);
-- OJO: SIMPLE es para el demo (el log no crece y la carga con TABLOCK es de registro mínimo). En producción suele ser FULL.
ALTER DATABASE BancoOptimizacion SET RECOVERY SIMPLE;
GO

USE BancoOptimizacion;
GO

-- PASO 3: tablas
-- OJO: Clientes y Cuentas tienen PK (clustered por defecto) porque las FK la necesitan, pero NINGUNA tiene índice
-- en las columnas por las que se busca (Documento, NumeroCuenta, ClienteId, CuentaId, Fecha). Ese es el punto del demo.
CREATE TABLE dbo.Clientes
(
    ClienteId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY CLUSTERED,
    Documento     VARCHAR(11)   NOT NULL,           -- cédula: 11 dígitos, VARCHAR a propósito (ver CASO 6)
    Nombre        NVARCHAR(100) NOT NULL,
    Email         VARCHAR(100)  NULL,
    Ciudad        NVARCHAR(50)  NOT NULL,
    FechaRegistro DATETIME2(0)  NOT NULL
);

CREATE TABLE dbo.Cuentas
(
    CuentaId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cuentas PRIMARY KEY CLUSTERED,
    -- OJO: SQL Server NO crea índice para una FOREIGN KEY. Hay que crearlo a mano (CASO 9).
    ClienteId     INT           NOT NULL CONSTRAINT FK_Cuentas_Clientes REFERENCES dbo.Clientes (ClienteId),
    NumeroCuenta  VARCHAR(10)   NOT NULL,           -- '1000012345'
    Tipo          VARCHAR(10)   NOT NULL,           -- AHORRO / CORRIENTE
    Moneda        CHAR(3)       NOT NULL,           -- DOP / USD
    Saldo         DECIMAL(18,2) NOT NULL,
    FechaApertura DATETIME2(0)  NOT NULL
);

-- OJO: sin PRIMARY KEY = heap (tabla sin índice clustered). Cada búsqueda es un Table Scan (CASO 1 lo arregla).
CREATE TABLE dbo.Transacciones
(
    TransaccionId   BIGINT IDENTITY(1,1) NOT NULL,
    CuentaId        INT           NOT NULL CONSTRAINT FK_Transacciones_Cuentas REFERENCES dbo.Cuentas (CuentaId),
    CuentaDestinoId INT           NULL     CONSTRAINT FK_Transacciones_CuentasDestino REFERENCES dbo.Cuentas (CuentaId),
    Tipo            VARCHAR(15)   NOT NULL,         -- DEPOSITO / RETIRO / TRANSFERENCIA
    Monto           DECIMAL(18,2) NOT NULL,
    Fecha           DATETIME2(0)  NOT NULL,         -- UTC
    Descripcion     NVARCHAR(200) NOT NULL
);
GO

PRINT 'Base BancoOptimizacion creada. Sigue con 02-generar-datos.sql';
GO
