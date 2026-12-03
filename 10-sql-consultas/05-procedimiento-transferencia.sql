/* PARA USAR ESTE ARCHIVO
   Qué hace: stored procedure de transferencia entre cuentas con BEGIN TRAN / COMMIT / ROLLBACK y TRY/CATCH:
             o se hacen el débito, el crédito y los dos movimientos, o no se hace nada.
   Depende de: 01-esquema.sql, 02-datos.sql y 04-vista-y-trigger.sql (para ver la auditoría).
   Al final hay pruebas: una transferencia buena y un caso por cada error. Cambian saldos: para volver a los
   datos originales corre otra vez 01-esquema.sql y 02-datos.sql. */

USE BancoSql;
GO

CREATE OR ALTER PROCEDURE dbo.sp_TransferirFondos
    @NumeroOrigen  CHAR(10),
    @NumeroDestino CHAR(10),
    @Monto         DECIMAL(18,2),
    @Descripcion   NVARCHAR(200)    = NULL,
    @Referencia    UNIQUEIDENTIFIER = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    -- SIN ESTO NO FUNCIONA bien: con XACT_ABORT ON cualquier error en tiempo de ejecución (una FK, un CHECK, un
    -- timeout del cliente) cancela la transacción completa. Sin él, algunos errores dejan la transacción abierta
    -- y con bloqueos tomados.
    SET XACT_ABORT ON;

    -- PASO 1: validaciones que no necesitan leer tablas. THROW corta el procedimiento ahí mismo.
    -- Los errores de usuario van del 50000 en adelante (los menores son de SQL Server).
    IF @Monto IS NULL OR @Monto <= 0
        THROW 50001, N'El monto debe ser mayor que cero.', 1;
    IF @NumeroOrigen = @NumeroDestino
        THROW 50002, N'La cuenta origen y la cuenta destino deben ser distintas.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @OrigenId INT, @DestinoId INT, @SaldoOrigen DECIMAL(18,2), @MonedaOrigen CHAR(3), @MonedaDestino CHAR(3);

        -- PASO 2: leer las dos cuentas con UPDLOCK: quedan bloqueadas hasta el COMMIT. Otra transferencia sobre la
        -- misma cuenta espera aquí y no puede leer el mismo saldo y gastarlo dos veces.
        SELECT  @OrigenId = CuentaId, @SaldoOrigen = Saldo, @MonedaOrigen = Moneda
        FROM    dbo.Cuentas WITH (UPDLOCK, ROWLOCK)
        WHERE   NumeroCuenta = @NumeroOrigen AND Estado = 'ACTIVA';

        SELECT  @DestinoId = CuentaId, @MonedaDestino = Moneda
        FROM    dbo.Cuentas WITH (UPDLOCK, ROWLOCK)
        WHERE   NumeroCuenta = @NumeroDestino AND Estado = 'ACTIVA';
        -- OJO: si una transferencia A→B y otra B→A corren a la vez, cada una puede quedarse esperando la cuenta
        -- de la otra (deadlock, error 1205). SQL Server cancela una, el CATCH hace ROLLBACK y la aplicación
        -- reintenta. Para evitarlo del todo, se bloquea siempre primero la cuenta de número menor.

        -- PASO 3: reglas de negocio.
        IF @OrigenId IS NULL
            THROW 50003, N'La cuenta origen no existe o no está activa.', 1;
        IF @DestinoId IS NULL
            THROW 50004, N'La cuenta destino no existe o no está activa.', 1;
        IF @MonedaOrigen <> @MonedaDestino
            THROW 50005, N'Las cuentas tienen monedas distintas.', 1;
        IF @SaldoOrigen < @Monto
            THROW 50006, N'Saldo insuficiente en la cuenta origen.', 1;

        -- PASO 4: débito y crédito (el trigger de auditoría guarda los dos cambios de saldo).
        UPDATE dbo.Cuentas SET Saldo = Saldo - @Monto WHERE CuentaId = @OrigenId;
        UPDATE dbo.Cuentas SET Saldo = Saldo + @Monto WHERE CuentaId = @DestinoId;

        -- PASO 5: los dos movimientos con la misma referencia.
        SET @Referencia = NEWID();
        DECLARE @Ahora DATETIME2(0) = SYSDATETIME();
        INSERT dbo.Transacciones (CuentaId, Tipo, Monto, Fecha, Descripcion, Referencia) VALUES
            (@OrigenId,  'TRANSFERENCIA_ENVIADA',  @Monto, @Ahora, @Descripcion, @Referencia),
            (@DestinoId, 'TRANSFERENCIA_RECIBIDA', @Monto, @Ahora, @Descripcion, @Referencia);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        -- OJO: preguntar por @@TRANCOUNT antes del ROLLBACK; si el error ocurrió antes del BEGIN TRANSACTION
        -- o la transacción ya se canceló, un ROLLBACK suelto da otro error que tapa el original.
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- CAMBIA AQUÍ: si tu enunciado pide guardar los errores, INSERT en una tabla de log DESPUÉS del ROLLBACK
        -- (antes, el ROLLBACK también borraría el log).
        THROW;   -- vuelve a lanzar el error original (número, mensaje y línea) a quien llamó
    END CATCH
END;
GO

/* =====================================================================================================
   Pruebas. Cada caso de error va en su propio TRY/CATCH para que el script siga con el siguiente.
   ===================================================================================================== */
SET NOCOUNT ON;

-- Caso 1: transferencia correcta de 1,500 de Ana (1000000001) a Luis (1000000004).
DECLARE @Ref UNIQUEIDENTIFIER;
EXEC dbo.sp_TransferirFondos
     @NumeroOrigen = '1000000001', @NumeroDestino = '1000000004', @Monto = 1500.00,
     @Descripcion = N'Pago de prueba', @Referencia = @Ref OUTPUT;

SELECT NumeroCuenta, Saldo FROM dbo.Cuentas WHERE NumeroCuenta IN ('1000000001', '1000000004') ORDER BY NumeroCuenta;
-- Resultado: 1000000001 = 32,500.00 (34,000 - 1,500) y 1000000004 = 26,500.00 (25,000 + 1,500).

SELECT CuentaId, Tipo, Monto FROM dbo.Transacciones WHERE Referencia = @Ref ORDER BY Tipo;
-- Resultado: dos filas con la misma referencia: cuenta 4 TRANSFERENCIA_RECIBIDA y cuenta 1 TRANSFERENCIA_ENVIADA.

SELECT CuentaId, SaldoAnterior, SaldoNuevo FROM dbo.AuditoriaSaldos ORDER BY AuditoriaId;
-- Resultado: 1 | 34,000.00 | 32,500.00 y 4 | 25,000.00 | 26,500.00 (las escribió el trigger).
GO

-- Casos de error: ninguno debe cambiar saldos ni crear movimientos.
DECLARE @MovimientosAntes INT = (SELECT COUNT(*) FROM dbo.Transacciones),
        @SaldoTotalAntes  DECIMAL(18,2) = (SELECT SUM(Saldo) FROM dbo.Cuentas);

DECLARE @Casos TABLE (Orden INT IDENTITY, Origen CHAR(10), Destino CHAR(10), Monto DECIMAL(18,2), Caso NVARCHAR(60));
INSERT @Casos (Origen, Destino, Monto, Caso) VALUES
('1000000001', '1000000004',     -50.00, N'monto negativo'),
('1000000001', '1000000001',     100.00, N'misma cuenta'),
('9999999999', '1000000004',     100.00, N'origen no existe'),
('1000000001', '1000000013',     100.00, N'destino cerrado'),
('1000000001', '1000000003',     100.00, N'pesos a dólares'),
('1000000010', '1000000004', 1000000.00, N'saldo insuficiente');

DECLARE @Orden INT = 1, @Origen CHAR(10), @Destino CHAR(10), @Monto DECIMAL(18,2), @Caso NVARCHAR(60);
WHILE @Orden <= (SELECT MAX(Orden) FROM @Casos)
BEGIN
    SELECT @Origen = Origen, @Destino = Destino, @Monto = Monto, @Caso = Caso FROM @Casos WHERE Orden = @Orden;
    BEGIN TRY
        EXEC dbo.sp_TransferirFondos @NumeroOrigen = @Origen, @NumeroDestino = @Destino, @Monto = @Monto;
        PRINT CONCAT(@Caso, N': NO falló (revisar)');
    END TRY
    BEGIN CATCH
        PRINT CONCAT(@Caso, N' -> error ', ERROR_NUMBER(), N': ', ERROR_MESSAGE());
    END CATCH
    SET @Orden += 1;
END;
-- Resultado (mensajes):
--   monto negativo -> error 50001: El monto debe ser mayor que cero.
--   misma cuenta -> error 50002: La cuenta origen y la cuenta destino deben ser distintas.
--   origen no existe -> error 50003: La cuenta origen no existe o no está activa.
--   destino cerrado -> error 50004: La cuenta destino no existe o no está activa.
--   pesos a dólares -> error 50005: Las cuentas tienen monedas distintas.
--   saldo insuficiente -> error 50006: Saldo insuficiente en la cuenta origen.

SELECT  CASE WHEN (SELECT COUNT(*)   FROM dbo.Transacciones) = @MovimientosAntes
              AND (SELECT SUM(Saldo) FROM dbo.Cuentas)       = @SaldoTotalAntes
              AND @@TRANCOUNT = 0
             THEN 'OK: los errores no dejaron cambios ni transacciones abiertas'
             ELSE 'REVISAR' END AS Verificacion;
-- Resultado: OK: los errores no dejaron cambios ni transacciones abiertas
