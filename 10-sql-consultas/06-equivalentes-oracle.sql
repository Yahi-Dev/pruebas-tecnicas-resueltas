/* PARA USAR ESTE ARCHIVO
   Qué hace: las mismas piezas de este ejercicio escritas en Oracle (PL/SQL), para cuando la prueba es en Oracle.
   OJO: es sintaxis de Oracle; NO corre en SQL Server. Probar en Oracle 12c o más nuevo (SQL Developer o SQL*Plus).
   La tabla completa de diferencias está en el README. */

-- 1. Autoincremento: secuencia (todas las versiones) o IDENTITY (12c+).
CREATE SEQUENCE seq_transacciones START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE cuentas (
    cuenta_id      NUMBER(10)     GENERATED ALWAYS AS IDENTITY CONSTRAINT pk_cuentas PRIMARY KEY,
    numero_cuenta  CHAR(10)       NOT NULL CONSTRAINT uq_cuentas_numero UNIQUE,
    cliente_id     NUMBER(10)     NOT NULL,
    moneda         CHAR(3)        DEFAULT 'DOP' NOT NULL,
    saldo          NUMBER(18,2)   DEFAULT 0 NOT NULL CONSTRAINT ck_cuentas_saldo CHECK (saldo >= 0),
    estado         VARCHAR2(10)   DEFAULT 'ACTIVA' NOT NULL,
    fecha_apertura DATE           NOT NULL          -- OJO: DATE en Oracle también guarda la hora
);

-- 2. Paginación: página 2 de 5 filas.
-- Oracle 12c+ (igual que SQL Server, pero sin exigir ORDER BY):
SELECT transaccion_id, cuenta_id, fecha, monto
FROM   transacciones
ORDER BY fecha DESC, transaccion_id DESC
OFFSET 5 ROWS FETCH NEXT 5 ROWS ONLY;

-- Oracle 11g o anterior: ROWNUM se asigna ANTES del ORDER BY, por eso hacen falta dos niveles.
SELECT *
FROM  (SELECT t.*, ROWNUM AS rn
       FROM  (SELECT transaccion_id, cuenta_id, fecha, monto
              FROM   transacciones
              ORDER BY fecha DESC, transaccion_id DESC) t
       WHERE ROWNUM <= 10)
WHERE  rn > 5;

-- 3. Top 3 (en SQL Server: SELECT TOP (3) ...).
SELECT numero_cuenta, saldo FROM cuentas ORDER BY saldo DESC FETCH FIRST 3 ROWS ONLY;

-- 4. Nulos, fechas y texto.
SELECT NVL(email, '(sin email)')                    AS con_nvl,          -- SQL Server: ISNULL
       NVL2(email, 'tiene', 'no tiene')             AS con_nvl2,         -- no existe en SQL Server
       nombre || ' (' || cedula || ')'              AS concatenado,      -- SQL Server: + o CONCAT
       SYSDATE                                      AS ahora,            -- SQL Server: GETDATE()
       TRUNC(SYSDATE, 'MM')                         AS primer_dia_mes,   -- SQL Server: DATEFROMPARTS(YEAR(..), MONTH(..), 1)
       ADD_MONTHS(SYSDATE, 1)                       AS en_un_mes,        -- SQL Server: DATEADD(MONTH, 1, ..)
       TO_CHAR(fecha_registro, 'DD/MM/YYYY')        AS fecha_texto       -- SQL Server: FORMAT o CONVERT
FROM   clientes;

SELECT 1 + 1 FROM dual;   -- en Oracle todo SELECT necesita FROM (antes de 23c); en SQL Server: SELECT 1 + 1

-- 5. Segundo salario más alto: igual que en SQL Server (DENSE_RANK y MAX son estándar).
SELECT nombre, salario
FROM  (SELECT nombre, salario, DENSE_RANK() OVER (ORDER BY salario DESC) AS puesto FROM empleados)
WHERE  puesto = 2;

-- 6. Procedimiento de transferencia en PL/SQL.
CREATE OR REPLACE PROCEDURE sp_transferir_fondos (
    p_numero_origen  IN  CHAR,
    p_numero_destino IN  CHAR,
    p_monto          IN  NUMBER,
    p_descripcion    IN  VARCHAR2 DEFAULT NULL,
    p_referencia     OUT VARCHAR2
) AS
    v_origen_id   cuentas.cuenta_id%TYPE;     -- %TYPE: el mismo tipo que la columna
    v_destino_id  cuentas.cuenta_id%TYPE;
    v_saldo       cuentas.saldo%TYPE;
BEGIN
    IF p_monto IS NULL OR p_monto <= 0 THEN
        RAISE_APPLICATION_ERROR(-20001, 'El monto debe ser mayor que cero.');   -- SQL Server: THROW 50001
    END IF;

    -- FOR UPDATE bloquea la fila hasta el COMMIT (SQL Server: WITH (UPDLOCK)).
    -- OJO: SELECT ... INTO sin filas lanza NO_DATA_FOUND (en SQL Server la variable queda en NULL).
    SELECT cuenta_id, saldo INTO v_origen_id, v_saldo
    FROM   cuentas
    WHERE  numero_cuenta = p_numero_origen AND estado = 'ACTIVA'
    FOR UPDATE;

    SELECT cuenta_id INTO v_destino_id
    FROM   cuentas
    WHERE  numero_cuenta = p_numero_destino AND estado = 'ACTIVA'
    FOR UPDATE;

    IF v_saldo < p_monto THEN
        RAISE_APPLICATION_ERROR(-20006, 'Saldo insuficiente en la cuenta origen.');
    END IF;

    UPDATE cuentas SET saldo = saldo - p_monto WHERE cuenta_id = v_origen_id;
    UPDATE cuentas SET saldo = saldo + p_monto WHERE cuenta_id = v_destino_id;

    p_referencia := RAWTOHEX(SYS_GUID());                                         -- SQL Server: NEWID()
    INSERT INTO transacciones (transaccion_id, cuenta_id, tipo, monto, fecha, descripcion, referencia)
    VALUES (seq_transacciones.NEXTVAL, v_origen_id, 'TRANSFERENCIA_ENVIADA', p_monto, SYSTIMESTAMP, p_descripcion, p_referencia);
    INSERT INTO transacciones (transaccion_id, cuenta_id, tipo, monto, fecha, descripcion, referencia)
    VALUES (seq_transacciones.NEXTVAL, v_destino_id, 'TRANSFERENCIA_RECIBIDA', p_monto, SYSTIMESTAMP, p_descripcion, p_referencia);

    -- No hay BEGIN TRANSACTION: en Oracle la transacción empieza sola con el primer INSERT/UPDATE/DELETE.
    COMMIT;
EXCEPTION
    WHEN NO_DATA_FOUND THEN
        ROLLBACK;
        RAISE_APPLICATION_ERROR(-20003, 'La cuenta origen o destino no existe o no está activa.');
    WHEN OTHERS THEN      -- SQL Server: BEGIN CATCH
        ROLLBACK;
        RAISE;            -- SQL Server: THROW;
END sp_transferir_fondos;
/

-- Llamarlo desde SQL*Plus o SQL Developer:
-- VARIABLE ref VARCHAR2(32)
-- EXEC sp_transferir_fondos('1000000001', '1000000004', 1500, 'Pago de prueba', :ref);
-- PRINT ref

-- 7. Trigger de auditoría. Oracle dispara por fila con FOR EACH ROW y usa :NEW y :OLD
--    (SQL Server dispara por sentencia y usa las tablas inserted y deleted).
CREATE OR REPLACE TRIGGER trg_cuentas_auditoria_saldo
AFTER UPDATE OF saldo ON cuentas
FOR EACH ROW
WHEN (NEW.saldo <> OLD.saldo)          -- en el WHEN van sin los dos puntos
BEGIN
    INSERT INTO auditoria_saldos (cuenta_id, saldo_anterior, saldo_nuevo, usuario, fecha)
    VALUES (:NEW.cuenta_id, :OLD.saldo, :NEW.saldo, USER, SYSTIMESTAMP);
END;
/
