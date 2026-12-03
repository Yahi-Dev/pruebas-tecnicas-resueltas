/* PARA USAR ESTE ARCHIVO
   Qué hace: crea la vista vw_ResumenCuentas (lo que vería un reporte o una pantalla de consulta) y el trigger
             trg_Cuentas_AuditoriaSaldo, que guarda en AuditoriaSaldos cada cambio de saldo con usuario y fecha.
   Depende de: 01-esquema.sql y 02-datos.sql.
   VA CONECTADO CON: 05-procedimiento-transferencia.sql, que cambia saldos y por eso dispara el trigger. */

USE BancoSql;
GO

-- PASO 1: la vista. Guarda la consulta, no los datos: cada SELECT a la vista vuelve a leer las tablas.
CREATE OR ALTER VIEW dbo.vw_ResumenCuentas
AS
SELECT  cu.CuentaId,
        cu.NumeroCuenta,
        cl.Cedula,
        cl.Nombre               AS Cliente,
        s.Nombre                AS Sucursal,
        cu.Tipo,
        cu.Moneda,
        cu.Saldo,
        cu.Estado,
        ISNULL(m.Movimientos, 0) AS Movimientos,
        m.UltimoMovimiento
FROM    dbo.Cuentas    AS cu
JOIN    dbo.Clientes   AS cl ON cl.ClienteId = cu.ClienteId
JOIN    dbo.Sucursales AS s  ON s.SucursalId = cu.SucursalId
-- LEFT JOIN a los movimientos ya agrupados: así las cuentas sin movimientos también salen (con 0).
LEFT JOIN (
    SELECT  CuentaId, COUNT(*) AS Movimientos, MAX(Fecha) AS UltimoMovimiento
    FROM    dbo.Transacciones
    GROUP BY CuentaId
) AS m ON m.CuentaId = cu.CuentaId;
-- OJO: una vista no lleva ORDER BY (da error salvo con TOP); el orden se pide al consultarla.
GO

-- PASO 2: el trigger de auditoría.
CREATE OR ALTER TRIGGER dbo.trg_Cuentas_AuditoriaSaldo
ON dbo.Cuentas
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;   -- sin esto el "(n rows affected)" del INSERT de abajo le llega al programa que hizo el UPDATE

    -- UPDATE(Saldo) es verdadero si la columna está en el SET, aunque el valor no cambie.
    IF NOT UPDATE(Saldo)
        RETURN;

    -- OJO: el trigger corre UNA vez por sentencia, no por fila. Un UPDATE de 10 cuentas trae 10 filas en
    -- inserted/deleted; por eso se inserta con INSERT ... SELECT y nunca con SELECT @variable = ... FROM inserted.
    INSERT dbo.AuditoriaSaldos (CuentaId, SaldoAnterior, SaldoNuevo)
    SELECT  i.CuentaId, d.Saldo, i.Saldo
    FROM    inserted AS i                                  -- valores nuevos
    JOIN    deleted  AS d ON d.CuentaId = i.CuentaId       -- valores de antes
    WHERE   i.Saldo <> d.Saldo;                            -- solo si de verdad cambió
END;
GO

-- PASO 3: probar los dos.
SELECT  NumeroCuenta, Cliente, Sucursal, Saldo, Movimientos, UltimoMovimiento
FROM    dbo.vw_ResumenCuentas
WHERE   Estado = 'ACTIVA' AND Moneda = 'DOP'
ORDER BY Saldo DESC;
-- Resultado: 11 cuentas activas en pesos; primero 1000000011 Rosa Castillo 190,000.00 con 6 movimientos.

-- Un UPDATE de varias filas a la vez: un cargo de 100 a las cuentas corrientes en pesos con saldo.
-- Va con ROLLBACK para no cambiar los datos del ejercicio; la auditoría también se deshace (está en la misma transacción).
BEGIN TRAN;
    UPDATE dbo.Cuentas
    SET    Saldo = Saldo - 100
    WHERE  Tipo = 'CORRIENTE' AND Moneda = 'DOP' AND Saldo >= 100;

    SELECT CuentaId, SaldoAnterior, SaldoNuevo, Usuario, Aplicacion FROM dbo.AuditoriaSaldos ORDER BY AuditoriaId;
    -- Resultado: 3 filas (cuentas 2, 5 y 11), cada una con 100 menos. Prueba que el trigger maneja varias filas.
ROLLBACK;
