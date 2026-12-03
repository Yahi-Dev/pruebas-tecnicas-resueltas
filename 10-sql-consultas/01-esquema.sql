/* PARA USAR ESTE ARCHIVO
   Qué hace: crea la base BancoSql y las tablas del ejercicio (sucursales, clientes, cuentas, transacciones,
             empleados y auditoría) con llaves primarias, foráneas, restricciones e índices.
   Depende de: nada. Se puede correr las veces que quieras: borra y vuelve a crear todo.
   Después: 02-datos.sql. Probado en SQL Server 2019 (LocalDB); funciona igual en 2016 o más nuevo. */

IF DB_ID('BancoSql') IS NULL
    CREATE DATABASE BancoSql;
GO
USE BancoSql;
GO

-- PASO 1: borrar en orden inverso a las dependencias (primero las tablas que apuntan a otras).
DROP PROCEDURE IF EXISTS dbo.sp_TransferirFondos;
DROP VIEW IF EXISTS dbo.vw_ResumenCuentas;
DROP TABLE IF EXISTS dbo.AuditoriaSaldos;
DROP TABLE IF EXISTS dbo.Transacciones;
DROP TABLE IF EXISTS dbo.Cuentas;
DROP TABLE IF EXISTS dbo.Empleados;
DROP TABLE IF EXISTS dbo.Clientes;
DROP TABLE IF EXISTS dbo.Sucursales;
GO

-- PASO 2: tablas. Nombres de restricciones explícitos (PK_, FK_, UQ_, CK_, DF_): si fallan, el error dice cuál fue.
CREATE TABLE dbo.Sucursales
(
    SucursalId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sucursales PRIMARY KEY,
    Nombre     NVARCHAR(100)     NOT NULL,
    Provincia  NVARCHAR(50)      NOT NULL
);

CREATE TABLE dbo.Clientes
(
    ClienteId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
    -- OJO: CHAR(11) y no BIGINT: una cédula que empieza con 0 perdería el cero.
    Cedula        CHAR(11)          NOT NULL CONSTRAINT UQ_Clientes_Cedula UNIQUE
                                             CONSTRAINT CK_Clientes_Cedula CHECK (Cedula NOT LIKE '%[^0-9]%'),
    Nombre        NVARCHAR(100)     NOT NULL,
    Email         NVARCHAR(150)     NULL,
    Provincia     NVARCHAR(50)      NOT NULL,
    FechaRegistro DATE              NOT NULL CONSTRAINT DF_Clientes_FechaRegistro DEFAULT (CAST(SYSDATETIME() AS DATE))
);

CREATE TABLE dbo.Cuentas
(
    CuentaId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cuentas PRIMARY KEY,
    NumeroCuenta  CHAR(10)          NOT NULL CONSTRAINT UQ_Cuentas_NumeroCuenta UNIQUE,
    ClienteId     INT               NOT NULL CONSTRAINT FK_Cuentas_Clientes REFERENCES dbo.Clientes (ClienteId),
    SucursalId    INT               NOT NULL CONSTRAINT FK_Cuentas_Sucursales REFERENCES dbo.Sucursales (SucursalId),
    Tipo          VARCHAR(10)       NOT NULL CONSTRAINT CK_Cuentas_Tipo CHECK (Tipo IN ('AHORRO', 'CORRIENTE')),
    Moneda        CHAR(3)           NOT NULL CONSTRAINT DF_Cuentas_Moneda DEFAULT ('DOP')
                                             CONSTRAINT CK_Cuentas_Moneda CHECK (Moneda IN ('DOP', 'USD')),
    -- OJO: dinero siempre en DECIMAL, nunca FLOAT (FLOAT redondea mal los centavos).
    -- El CHECK es la última defensa: aunque un programa falle, la base no acepta un saldo negativo.
    Saldo         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Cuentas_Saldo DEFAULT (0)
                                             CONSTRAINT CK_Cuentas_Saldo CHECK (Saldo >= 0),
    Estado        VARCHAR(10)       NOT NULL CONSTRAINT DF_Cuentas_Estado DEFAULT ('ACTIVA')
                                             CONSTRAINT CK_Cuentas_Estado CHECK (Estado IN ('ACTIVA', 'INACTIVA', 'CERRADA')),
    FechaApertura DATE              NOT NULL
);

CREATE TABLE dbo.Transacciones
(
    TransaccionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Transacciones PRIMARY KEY,
    CuentaId      INT                  NOT NULL CONSTRAINT FK_Transacciones_Cuentas REFERENCES dbo.Cuentas (CuentaId),
    Tipo          VARCHAR(25)          NOT NULL CONSTRAINT CK_Transacciones_Tipo
                      CHECK (Tipo IN ('DEPOSITO', 'RETIRO', 'TRANSFERENCIA_ENVIADA', 'TRANSFERENCIA_RECIBIDA')),
    -- El monto siempre es positivo; el Tipo dice si suma o resta.
    Monto         DECIMAL(18,2)        NOT NULL CONSTRAINT CK_Transacciones_Monto CHECK (Monto > 0),
    Fecha         DATETIME2(0)         NOT NULL,
    Descripcion   NVARCHAR(200)        NULL,
    -- Las dos patas de una transferencia (enviada y recibida) comparten la misma referencia.
    Referencia    UNIQUEIDENTIFIER     NULL
);

CREATE TABLE dbo.Empleados
(
    EmpleadoId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Empleados PRIMARY KEY,
    Nombre       NVARCHAR(100)     NOT NULL,
    Departamento NVARCHAR(50)      NOT NULL,
    Salario      DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Empleados_Salario CHECK (Salario > 0),
    -- Llave foránea a la misma tabla: el supervisor también es un empleado (para el self join y el CTE recursivo).
    SupervisorId INT               NULL     CONSTRAINT FK_Empleados_Supervisor REFERENCES dbo.Empleados (EmpleadoId),
    SucursalId   INT               NOT NULL CONSTRAINT FK_Empleados_Sucursales REFERENCES dbo.Sucursales (SucursalId),
    FechaIngreso DATE              NOT NULL
);

-- La llena el trigger de 04-vista-y-trigger.sql cada vez que cambia un saldo.
CREATE TABLE dbo.AuditoriaSaldos
(
    AuditoriaId   BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditoriaSaldos PRIMARY KEY,
    CuentaId      INT                  NOT NULL,
    SaldoAnterior DECIMAL(18,2)        NOT NULL,
    SaldoNuevo    DECIMAL(18,2)        NOT NULL,
    Usuario       NVARCHAR(128)        NOT NULL CONSTRAINT DF_AuditoriaSaldos_Usuario DEFAULT (SUSER_SNAME()),
    Aplicacion    NVARCHAR(128)        NULL     CONSTRAINT DF_AuditoriaSaldos_Aplicacion DEFAULT (APP_NAME()),
    Fecha         DATETIME2(3)         NOT NULL CONSTRAINT DF_AuditoriaSaldos_Fecha DEFAULT (SYSDATETIME())
);
GO

-- PASO 3: índices.
-- OJO: SQL Server NO crea índices para las llaves foráneas (solo para PK y UNIQUE). Sin ellos, cada JOIN
-- por esa columna y cada DELETE en la tabla padre recorre la tabla hija completa.
CREATE INDEX IX_Cuentas_ClienteId ON dbo.Cuentas (ClienteId);
CREATE INDEX IX_Cuentas_SucursalId ON dbo.Cuentas (SucursalId);
CREATE INDEX IX_Empleados_SupervisorId ON dbo.Empleados (SupervisorId);

-- Estado de cuenta: "movimientos de la cuenta X entre dos fechas". INCLUDE evita volver a la tabla por Tipo y Monto.
CREATE INDEX IX_Transacciones_CuentaId_Fecha ON dbo.Transacciones (CuentaId, Fecha) INCLUDE (Tipo, Monto);

-- Reportes por período ("total depositado por mes") que no filtran por cuenta.
CREATE INDEX IX_Transacciones_Fecha ON dbo.Transacciones (Fecha) INCLUDE (CuentaId, Tipo, Monto);
GO

PRINT 'Esquema creado: 6 tablas y 5 índices además de PK y UNIQUE.';
