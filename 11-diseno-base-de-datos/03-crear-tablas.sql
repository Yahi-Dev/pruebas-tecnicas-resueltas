/* PARA USAR ESTE ARCHIVO
   Qué hace: crea la base DisenoPrestamos con el modelo en 3FN de 01-modelo-er.md y 02-normalizacion.md:
             13 tablas con llaves primarias (simples y compuestas), foráneas, UNIQUE, CHECK, DEFAULT,
             una columna calculada e índices (incluidos dos filtrados).
   Depende de: nada. Se puede correr varias veces: borra y vuelve a crear las tablas.
   Después: 04-datos-y-consultas.sql. Probado en SQL Server 2019 (LocalDB). */

-- SIN ESTO NO FUNCIONA: los índices filtrados exigen QUOTED_IDENTIFIER y ANSI_NULLS en ON al crearlos y en cada
-- INSERT/UPDATE de esas tablas. sqlcmd arranca con QUOTED_IDENTIFIER en OFF (SSMS no) y el error es
-- "CREATE INDEX failed because the following SET options have incorrect settings: 'QUOTED_IDENTIFIER'".
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF DB_ID('DisenoPrestamos') IS NULL
    CREATE DATABASE DisenoPrestamos;
GO
USE DisenoPrestamos;
GO

-- PASO 1: borrar en orden inverso (primero las tablas hijas).
DROP TABLE IF EXISTS dbo.PagoAplicaciones, dbo.Pagos, dbo.Cuotas, dbo.Garantias, dbo.PrestamoGarantes, dbo.Prestamos,
                     dbo.ProductosPrestamo, dbo.TelefonosCliente, dbo.Clientes, dbo.Oficiales, dbo.Sucursales,
                     dbo.Municipios, dbo.Provincias;
GO

-- PASO 2: catálogos.
CREATE TABLE dbo.Provincias
(
    ProvinciaId SMALLINT     NOT NULL CONSTRAINT PK_Provincias PRIMARY KEY,   -- sin IDENTITY: códigos fijos y conocidos
    Nombre      NVARCHAR(60) NOT NULL CONSTRAINT UQ_Provincias_Nombre UNIQUE
);

CREATE TABLE dbo.Municipios
(
    MunicipioId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Municipios PRIMARY KEY,
    ProvinciaId SMALLINT          NOT NULL CONSTRAINT FK_Municipios_Provincias REFERENCES dbo.Provincias (ProvinciaId),
    Nombre      NVARCHAR(80)      NOT NULL,
    -- El mismo nombre puede existir en dos provincias, pero no dos veces en la misma.
    CONSTRAINT UQ_Municipios_Provincia_Nombre UNIQUE (ProvinciaId, Nombre)
);

CREATE TABLE dbo.Sucursales
(
    SucursalId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sucursales PRIMARY KEY,
    Nombre      NVARCHAR(80)      NOT NULL CONSTRAINT UQ_Sucursales_Nombre UNIQUE,
    MunicipioId INT               NOT NULL CONSTRAINT FK_Sucursales_Municipios REFERENCES dbo.Municipios (MunicipioId)
);

CREATE TABLE dbo.Oficiales
(
    OficialId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Oficiales PRIMARY KEY,
    Nombre     NVARCHAR(100)     NOT NULL,
    Email      NVARCHAR(150)     NOT NULL CONSTRAINT UQ_Oficiales_Email UNIQUE,
    SucursalId INT               NOT NULL CONSTRAINT FK_Oficiales_Sucursales REFERENCES dbo.Sucursales (SucursalId),
    -- OJO: un oficial que se va no se borra (tiene préstamos asociados); se desactiva.
    Activo     BIT               NOT NULL CONSTRAINT DF_Oficiales_Activo DEFAULT (1)
);

CREATE TABLE dbo.ProductosPrestamo
(
    ProductoId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductosPrestamo PRIMARY KEY,
    Codigo           VARCHAR(10)       NOT NULL CONSTRAINT UQ_ProductosPrestamo_Codigo UNIQUE,
    Nombre           NVARCHAR(80)      NOT NULL,
    TasaAnualMinima  DECIMAL(5,2)      NOT NULL,
    TasaAnualMaxima  DECIMAL(5,2)      NOT NULL,
    PlazoMaximoMeses SMALLINT          NOT NULL CONSTRAINT CK_ProductosPrestamo_Plazo CHECK (PlazoMaximoMeses BETWEEN 1 AND 360),
    MontoMaximo      DECIMAL(18,2)     NOT NULL CONSTRAINT CK_ProductosPrestamo_Monto CHECK (MontoMaximo > 0),
    RequiereGarantia BIT               NOT NULL CONSTRAINT DF_ProductosPrestamo_Garantia DEFAULT (0),
    -- CHECK de tabla: compara dos columnas de la misma fila.
    CONSTRAINT CK_ProductosPrestamo_Tasas CHECK (TasaAnualMinima > 0 AND TasaAnualMinima <= TasaAnualMaxima AND TasaAnualMaxima <= 100)
);
GO

-- PASO 3: personas.
CREATE TABLE dbo.Clientes
(
    -- Llave sustituta (ClienteId) + llave natural única (Cedula). Las FK apuntan al Id: si una cédula se corrige,
    -- no hay que tocar préstamos ni pagos.
    ClienteId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clientes PRIMARY KEY,
    Cedula          CHAR(11)          NOT NULL CONSTRAINT UQ_Clientes_Cedula UNIQUE
                                               CONSTRAINT CK_Clientes_Cedula CHECK (Cedula NOT LIKE '%[^0-9]%'),
    Nombres         NVARCHAR(60)      NOT NULL,
    Apellidos       NVARCHAR(60)      NOT NULL,
    FechaNacimiento DATE              NOT NULL CONSTRAINT CK_Clientes_FechaNacimiento CHECK (FechaNacimiento >= '1900-01-01'),
    Email           NVARCHAR(150)     NULL,
    MunicipioId     INT               NOT NULL CONSTRAINT FK_Clientes_Municipios REFERENCES dbo.Municipios (MunicipioId),
    Direccion       NVARCHAR(200)     NOT NULL,
    IngresoMensual  DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Clientes_Ingreso CHECK (IngresoMensual >= 0),
    FechaRegistro   DATETIME2(0)      NOT NULL CONSTRAINT DF_Clientes_FechaRegistro DEFAULT (SYSDATETIME())
);

CREATE TABLE dbo.TelefonosCliente
(
    TelefonoId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TelefonosCliente PRIMARY KEY,
    ClienteId   INT               NOT NULL CONSTRAINT FK_TelefonosCliente_Clientes REFERENCES dbo.Clientes (ClienteId)
                                           ON DELETE CASCADE,   -- el teléfono no tiene sentido sin su cliente
    Numero      VARCHAR(15)       NOT NULL,
    Tipo        VARCHAR(10)       NOT NULL CONSTRAINT CK_TelefonosCliente_Tipo CHECK (Tipo IN ('MOVIL', 'CASA', 'TRABAJO')),
    EsPrincipal BIT               NOT NULL CONSTRAINT DF_TelefonosCliente_Principal DEFAULT (0),
    CONSTRAINT UQ_TelefonosCliente_Cliente_Numero UNIQUE (ClienteId, Numero)
);
GO

-- PASO 4: el préstamo y lo que cuelga de él.
CREATE TABLE dbo.Prestamos
(
    PrestamoId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Prestamos PRIMARY KEY,
    NumeroPrestamo  VARCHAR(12)       NOT NULL CONSTRAINT UQ_Prestamos_Numero UNIQUE,
    ClienteId       INT               NOT NULL CONSTRAINT FK_Prestamos_Clientes REFERENCES dbo.Clientes (ClienteId),
    ProductoId      INT               NOT NULL CONSTRAINT FK_Prestamos_Productos REFERENCES dbo.ProductosPrestamo (ProductoId),
    OficialId       INT               NOT NULL CONSTRAINT FK_Prestamos_Oficiales REFERENCES dbo.Oficiales (OficialId),
    SucursalId      INT               NOT NULL CONSTRAINT FK_Prestamos_Sucursales REFERENCES dbo.Sucursales (SucursalId),
    Monto           DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Prestamos_Monto CHECK (Monto > 0),
    -- Tasa PACTADA en el contrato (no es copia de la del producto: ver 02-normalizacion.md).
    TasaAnual       DECIMAL(5,2)      NOT NULL CONSTRAINT CK_Prestamos_Tasa CHECK (TasaAnual > 0 AND TasaAnual <= 100),
    PlazoMeses      SMALLINT          NOT NULL CONSTRAINT CK_Prestamos_Plazo CHECK (PlazoMeses BETWEEN 1 AND 360),
    FechaSolicitud  DATE              NOT NULL,
    FechaAprobacion DATE              NULL,
    FechaDesembolso DATE              NULL,
    Estado          VARCHAR(12)       NOT NULL CONSTRAINT DF_Prestamos_Estado DEFAULT ('SOLICITADO')
                    CONSTRAINT CK_Prestamos_Estado CHECK (Estado IN ('SOLICITADO', 'APROBADO', 'RECHAZADO', 'DESEMBOLSADO', 'SALDADO')),
    -- Reglas entre columnas de la misma fila: las fechas van en orden y un préstamo desembolsado tiene fecha.
    -- OJO: un CHECK que da NULL (desconocido) SE ACEPTA; por eso los IS NULL van escritos a mano.
    CONSTRAINT CK_Prestamos_Fechas CHECK (
        (FechaAprobacion IS NULL OR FechaAprobacion >= FechaSolicitud)
        AND (FechaDesembolso IS NULL OR (FechaAprobacion IS NOT NULL AND FechaDesembolso >= FechaAprobacion))),
    CONSTRAINT CK_Prestamos_Desembolso CHECK (Estado NOT IN ('DESEMBOLSADO', 'SALDADO') OR FechaDesembolso IS NOT NULL)
);
-- OJO: "la tasa debe estar dentro del rango del producto" compara dos tablas y un CHECK no puede hacerlo.
-- Se valida en el procedimiento o en la aplicación que crea el préstamo (o con un trigger).

CREATE TABLE dbo.PrestamoGarantes
(
    PrestamoId INT NOT NULL CONSTRAINT FK_PrestamoGarantes_Prestamos REFERENCES dbo.Prestamos (PrestamoId),
    ClienteId  INT NOT NULL CONSTRAINT FK_PrestamoGarantes_Clientes REFERENCES dbo.Clientes (ClienteId),
    -- PK compuesta: el mismo garante no puede estar dos veces en el mismo préstamo.
    CONSTRAINT PK_PrestamoGarantes PRIMARY KEY (PrestamoId, ClienteId)
);

CREATE TABLE dbo.Garantias
(
    GarantiaId    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Garantias PRIMARY KEY,
    PrestamoId    INT               NOT NULL CONSTRAINT FK_Garantias_Prestamos REFERENCES dbo.Prestamos (PrestamoId),
    Tipo          VARCHAR(12)       NOT NULL CONSTRAINT CK_Garantias_Tipo CHECK (Tipo IN ('VEHICULO', 'INMUEBLE', 'CERTIFICADO')),
    Descripcion   NVARCHAR(200)     NOT NULL,
    ValorTasado   DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Garantias_Valor CHECK (ValorTasado > 0),
    FechaTasacion DATE              NOT NULL
);

CREATE TABLE dbo.Cuotas
(
    PrestamoId       INT           NOT NULL CONSTRAINT FK_Cuotas_Prestamos REFERENCES dbo.Prestamos (PrestamoId),
    NumeroCuota      SMALLINT      NOT NULL CONSTRAINT CK_Cuotas_Numero CHECK (NumeroCuota >= 1),
    FechaVencimiento DATE          NOT NULL,
    Capital          DECIMAL(18,2) NOT NULL CONSTRAINT CK_Cuotas_Capital CHECK (Capital >= 0),
    Interes          DECIMAL(18,2) NOT NULL CONSTRAINT CK_Cuotas_Interes CHECK (Interes >= 0),
    -- Columna calculada: no se puede guardar un total que no cuadre con sus partes.
    MontoCuota       AS (Capital + Interes) PERSISTED,
    CapitalPagado    DECIMAL(18,2) NOT NULL CONSTRAINT DF_Cuotas_CapitalPagado DEFAULT (0),
    InteresPagado    DECIMAL(18,2) NOT NULL CONSTRAINT DF_Cuotas_InteresPagado DEFAULT (0),
    Estado           VARCHAR(10)   NOT NULL CONSTRAINT DF_Cuotas_Estado DEFAULT ('PENDIENTE')
                     CONSTRAINT CK_Cuotas_Estado CHECK (Estado IN ('PENDIENTE', 'PARCIAL', 'PAGADA')),
    CONSTRAINT PK_Cuotas PRIMARY KEY (PrestamoId, NumeroCuota),
    CONSTRAINT CK_Cuotas_Pagado CHECK (CapitalPagado BETWEEN 0 AND Capital AND InteresPagado BETWEEN 0 AND Interes)
);
-- "Vencida" NO es un estado guardado: se calcula con FechaVencimiento < hoy AND Estado <> 'PAGADA'.

CREATE TABLE dbo.Pagos
(
    PagoId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pagos PRIMARY KEY,
    PrestamoId INT                  NOT NULL CONSTRAINT FK_Pagos_Prestamos REFERENCES dbo.Prestamos (PrestamoId),
    FechaPago  DATETIME2(0)         NOT NULL,
    Monto      DECIMAL(18,2)        NOT NULL CONSTRAINT CK_Pagos_Monto CHECK (Monto > 0),
    Canal      VARCHAR(20)          NOT NULL CONSTRAINT CK_Pagos_Canal CHECK (Canal IN ('VENTANILLA', 'TRANSFERENCIA', 'DEBITO_AUTOMATICO')),
    -- Referencia del canal (número de transacción del banco). Única: el mismo pago no entra dos veces.
    Referencia VARCHAR(40)          NULL,
    -- Para que PagoAplicaciones pueda exigir que el pago y la cuota sean del MISMO préstamo (ver abajo).
    CONSTRAINT UQ_Pagos_Pago_Prestamo UNIQUE (PagoId, PrestamoId)
);

CREATE TABLE dbo.PagoAplicaciones
(
    PagoId       BIGINT        NOT NULL,
    PrestamoId   INT           NOT NULL,
    NumeroCuota  SMALLINT      NOT NULL,
    MontoCapital DECIMAL(18,2) NOT NULL CONSTRAINT DF_PagoAplicaciones_Capital DEFAULT (0),
    MontoInteres DECIMAL(18,2) NOT NULL CONSTRAINT DF_PagoAplicaciones_Interes DEFAULT (0),
    MontoMora    DECIMAL(18,2) NOT NULL CONSTRAINT DF_PagoAplicaciones_Mora DEFAULT (0),
    CONSTRAINT PK_PagoAplicaciones PRIMARY KEY (PagoId, NumeroCuota),
    -- Dos FK compuestas que comparten PrestamoId: la base garantiza que un pago del préstamo A
    -- no se aplique a una cuota del préstamo B.
    CONSTRAINT FK_PagoAplicaciones_Pagos  FOREIGN KEY (PagoId, PrestamoId) REFERENCES dbo.Pagos (PagoId, PrestamoId),
    CONSTRAINT FK_PagoAplicaciones_Cuotas FOREIGN KEY (PrestamoId, NumeroCuota) REFERENCES dbo.Cuotas (PrestamoId, NumeroCuota),
    CONSTRAINT CK_PagoAplicaciones_Montos CHECK (MontoCapital >= 0 AND MontoInteres >= 0 AND MontoMora >= 0
                                                 AND MontoCapital + MontoInteres + MontoMora > 0)
);
GO

-- PASO 5: índices. SQL Server indexa solo PK y UNIQUE; las FK se indexan a mano según las consultas.
CREATE INDEX IX_Municipios_ProvinciaId      ON dbo.Municipios (ProvinciaId);
CREATE INDEX IX_Clientes_MunicipioId        ON dbo.Clientes (MunicipioId);
CREATE INDEX IX_Prestamos_ClienteId         ON dbo.Prestamos (ClienteId) INCLUDE (Estado);   -- "préstamos del cliente"
CREATE INDEX IX_Prestamos_OficialId         ON dbo.Prestamos (OficialId);
CREATE INDEX IX_Prestamos_ProductoId        ON dbo.Prestamos (ProductoId);
CREATE INDEX IX_PrestamoGarantes_ClienteId  ON dbo.PrestamoGarantes (ClienteId);            -- "¿de qué préstamos es garante?"
CREATE INDEX IX_Garantias_PrestamoId        ON dbo.Garantias (PrestamoId);
CREATE INDEX IX_Pagos_PrestamoId_Fecha      ON dbo.Pagos (PrestamoId, FechaPago);
CREATE INDEX IX_PagoAplicaciones_Cuota      ON dbo.PagoAplicaciones (PrestamoId, NumeroCuota);

-- Índices filtrados: pequeños porque solo guardan las filas que importan.
-- Cobros: "cuotas sin pagar que vencen antes de X" (las pagadas, que son la mayoría, no entran al índice).
CREATE INDEX IX_Cuotas_Pendientes ON dbo.Cuotas (FechaVencimiento) INCLUDE (Capital, Interes, CapitalPagado, InteresPagado)
    WHERE Estado <> 'PAGADA';
-- Un solo teléfono principal por cliente (UNIQUE solo entre las filas con EsPrincipal = 1).
CREATE UNIQUE INDEX UX_TelefonosCliente_Principal ON dbo.TelefonosCliente (ClienteId) WHERE EsPrincipal = 1;
-- Email y Referencia opcionales pero únicos cuando vienen (un UNIQUE normal solo deja un NULL).
CREATE UNIQUE INDEX UX_Clientes_Email   ON dbo.Clientes (Email)  WHERE Email IS NOT NULL;
CREATE UNIQUE INDEX UX_Pagos_Referencia ON dbo.Pagos (Referencia) WHERE Referencia IS NOT NULL;
GO

PRINT 'DisenoPrestamos creada: 13 tablas.';
