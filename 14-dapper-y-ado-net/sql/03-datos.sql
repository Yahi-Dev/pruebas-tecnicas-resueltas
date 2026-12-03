-- PARA USAR ESTE ARCHIVO
-- Qué hace: cuentas de ejemplo para probar la API. Como 02-esquema.sql crea las tablas de cero, los Id son siempre 1 a 4.
-- CAMBIA AQUÍ: los datos.

SET NOCOUNT ON;

INSERT INTO dbo.Cuentas (NumeroCuenta, Titular, Tipo, Saldo, Activa)
VALUES ('1000000001', N'Ana Martínez',   'Ahorro',    50000.00, 1),
       ('1000000002', N'Luis Rodríguez', 'Corriente', 20000.00, 1),
       ('1000000003', N'Carmen Peña',    'Ahorro',        0.00, 1),
       ('1000000004', N'José Fernández', 'Ahorro',     1500.00, 0);   -- inactiva
GO
