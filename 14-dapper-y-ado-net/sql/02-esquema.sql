-- PARA USAR ESTE ARCHIVO
-- Qué hace: tablas Cuentas y Movimientos y los dos procedimientos que llaman los repositorios:
--           sp_Cuentas_Crear (devuelve el Id en un parámetro OUTPUT) y sp_Transferir (BEGIN TRAN + TRY/CATCH).
-- Dónde se corre: en la base CuentasDapperAdo (01-crear-base.sql deja la sesión ahí). No tiene USE porque los tests
--                 lo corren en su propia base temporal.
-- OJO: borra y vuelve a crear todo. Después corre 03-datos.sql.
-- VA CONECTADO CON: Datos/ErroresSql.cs, que traduce los THROW 50001-50004 de sp_Transferir.

SET NOCOUNT ON;
GO

DROP PROCEDURE IF EXISTS dbo.sp_Transferir;
DROP PROCEDURE IF EXISTS dbo.sp_Cuentas_Crear;
DROP TABLE IF EXISTS dbo.Movimientos;
DROP TABLE IF EXISTS dbo.Cuentas;
GO

CREATE TABLE dbo.Cuentas
(
    Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cuentas PRIMARY KEY,
    NumeroCuenta  VARCHAR(20)       NOT NULL CONSTRAINT UQ_Cuentas_NumeroCuenta UNIQUE,
    Titular       NVARCHAR(100)     NOT NULL,
    -- Se guarda el nombre del enum de C# (TipoCuenta) tal cual.
    Tipo          VARCHAR(10)       NOT NULL CONSTRAINT CK_Cuentas_Tipo CHECK (Tipo IN ('Ahorro', 'Corriente')),
    Saldo         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Cuentas_Saldo DEFAULT (0)
                                             CONSTRAINT CK_Cuentas_Saldo CHECK (Saldo >= 0),
    Activa        BIT               NOT NULL CONSTRAINT DF_Cuentas_Activa DEFAULT (1),
    FechaCreacion DATETIME2(0)      NOT NULL CONSTRAINT DF_Cuentas_FechaCreacion DEFAULT (SYSUTCDATETIME())
);

CREATE TABLE dbo.Movimientos
(
    Id         BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Movimientos PRIMARY KEY,
    CuentaId   INT              NOT NULL CONSTRAINT FK_Movimientos_Cuentas REFERENCES dbo.Cuentas (Id),
    Tipo       VARCHAR(10)      NOT NULL CONSTRAINT CK_Movimientos_Tipo CHECK (Tipo IN ('Debito', 'Credito')),
    Monto      DECIMAL(18,2)    NOT NULL CONSTRAINT CK_Movimientos_Monto CHECK (Monto > 0),
    Referencia UNIQUEIDENTIFIER NOT NULL,   -- la misma en el débito y el crédito de una transferencia
    Fecha      DATETIME2(3)     NOT NULL CONSTRAINT DF_Movimientos_Fecha DEFAULT (SYSUTCDATETIME())
);

CREATE INDEX IX_Movimientos_CuentaId_Fecha ON dbo.Movimientos (CuentaId, Fecha);
GO

-- Crea una cuenta y devuelve el Id nuevo en un parámetro OUTPUT.
CREATE PROCEDURE dbo.sp_Cuentas_Crear
    @NumeroCuenta VARCHAR(20),
    @Titular      NVARCHAR(100),
    @Tipo         VARCHAR(10),
    @SaldoInicial DECIMAL(18,2),
    @Id           INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Cuentas (NumeroCuenta, Titular, Tipo, Saldo)
    VALUES (@NumeroCuenta, @Titular, @Tipo, @SaldoInicial);

    -- OJO: SCOPE_IDENTITY() y no @@IDENTITY, que puede devolver el Id que generó un trigger en otra tabla.
    SET @Id = CAST(SCOPE_IDENTITY() AS INT);
END
GO

-- Transferencia completa dentro de la base: o se hace todo o no se hace nada.
-- Errores de negocio (los traduce Datos/ErroresSql.cs):
--   50001 saldo insuficiente, 50002 cuenta inexistente o inactiva, 50003 monto inválido, 50004 misma cuenta.
CREATE PROCEDURE dbo.sp_Transferir
    @OrigenId  INT,
    @DestinoId INT,
    @Monto     DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    -- SIN ESTO NO FUNCIONA bien: con XACT_ABORT OFF, un error en medio (o el timeout del cliente) puede dejar la
    -- transacción abierta y las filas bloqueadas.
    SET XACT_ABORT ON;

    IF @Monto IS NULL OR @Monto <= 0
        THROW 50003, N'El monto debe ser mayor que cero.', 1;
    IF @OrigenId = @DestinoId
        THROW 50004, N'La cuenta de origen y la de destino son la misma.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- UPDLOCK: la fila queda bloqueada hasta el COMMIT. Otra transferencia de la misma cuenta espera aquí en vez
        -- de leer el mismo saldo y gastarlo dos veces.
        DECLARE @SaldoOrigen DECIMAL(18,2);
        SELECT @SaldoOrigen = Saldo
        FROM   dbo.Cuentas WITH (UPDLOCK, ROWLOCK)
        WHERE  Id = @OrigenId AND Activa = 1;

        IF @SaldoOrigen IS NULL
            THROW 50002, N'La cuenta de origen no existe o está inactiva.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.Cuentas WITH (UPDLOCK, ROWLOCK) WHERE Id = @DestinoId AND Activa = 1)
            THROW 50002, N'La cuenta de destino no existe o está inactiva.', 1;

        IF @SaldoOrigen < @Monto
            THROW 50001, N'Saldo insuficiente.', 1;

        DECLARE @Referencia UNIQUEIDENTIFIER = NEWID();

        UPDATE dbo.Cuentas SET Saldo = Saldo - @Monto WHERE Id = @OrigenId;
        UPDATE dbo.Cuentas SET Saldo = Saldo + @Monto WHERE Id = @DestinoId;

        INSERT INTO dbo.Movimientos (CuentaId, Tipo, Monto, Referencia)
        VALUES (@OrigenId, 'Debito', @Monto, @Referencia),
               (@DestinoId, 'Credito', @Monto, @Referencia);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;   -- relanza el error original (mismo número y mensaje): .NET lo recibe como SqlException
    END CATCH
END
GO
