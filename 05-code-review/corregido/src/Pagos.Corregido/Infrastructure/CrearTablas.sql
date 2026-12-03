-- PARA USAR ESTE ARCHIVO
-- Qué hace: tablas mínimas que usa PagoRepository: dinero en DECIMAL(18,2), fechas UTC, sin CVV ni número completo.
-- Dónde va: scripts de base de datos (o conviértelo en una migración).
-- Depende de: SQL Server o LocalDB.
-- Ejecutar: sqlcmd -S "(localdb)\MSSQLLocalDB" -d PagosRevision05 -b -i CrearTablas.sql

CREATE TABLE Clientes (
    Id     INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL,
    Email  NVARCHAR(200) NOT NULL
);

CREATE TABLE Prestamos (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    ClienteId      INT NOT NULL REFERENCES Clientes(Id),
    Descripcion    NVARCHAR(100) NOT NULL,
    SaldoPendiente DECIMAL(18,2) NOT NULL
);

-- OJO: no hay columna para el número completo ni para el CVV. Si alguien la pide, la respuesta es PCI DSS.
CREATE TABLE Pagos (
    Id                 UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ClaveIdempotencia  NVARCHAR(64)     NOT NULL,
    ClienteId          INT              NOT NULL REFERENCES Clientes(Id),
    PrestamoId         INT              NOT NULL REFERENCES Prestamos(Id),
    Ultimos4Tarjeta    CHAR(4)          NOT NULL,
    TipoTarjeta        INT              NOT NULL,
    Monto              DECIMAL(18,2)    NOT NULL CHECK (Monto > 0),
    Comision           DECIMAL(18,2)    NOT NULL,
    CodigoAutorizacion NVARCHAR(20)     NOT NULL,
    FechaUtc           DATETIME2        NOT NULL
);

-- SIN ESTO NO FUNCIONA la idempotencia con dos peticiones simultáneas: el índice único hace fallar a la segunda
-- (error 2601) y PagoRepository la convierte en PagoDuplicadoException.
CREATE UNIQUE INDEX UX_Pagos_ClaveIdempotencia ON Pagos (ClaveIdempotencia);

-- Para el historial por cliente ordenado por fecha (la consulta paginada del repositorio).
CREATE INDEX IX_Pagos_ClienteId_FechaUtc ON Pagos (ClienteId, FechaUtc DESC);
