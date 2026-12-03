// PARA USAR ESTE ARCHIVO
// Qué hace: los mismos datos del proyecto 10 (02-datos.sql) en listas en memoria: 12 clientes, 15 cuentas y
//           46 transacciones. Así cada ejercicio de LINQ se puede comparar con su consulta SQL.
// Dónde va: Datos/
// Depende de: Modelos.cs.
// Casos a propósito: el cliente 10 no tiene cuentas, las cuentas 13 y 14 no tienen movimientos, la cuenta 4 tiene
// un depósito duplicado, los clientes 1 y 11 comparten email y el cliente 6 no tiene email.
// CAMBIA AQUÍ: si el enunciado trae sus propios datos, reemplaza las listas con el mismo formato.

namespace LinqEjercicios.Datos;

public static class DatosDePrueba
{
    public static readonly IReadOnlyList<Cliente> Clientes =
    [
        new(1,  "00100000001", "Ana Martínez",       "ana.martinez@correo.com",   "Distrito Nacional", new(2020, 3, 15)),
        new(2,  "00100000002", "Luis Rodríguez",     "luis.rodriguez@correo.com", "Santiago",          new(2021, 7, 1)),
        new(3,  "00100000003", "Carmen Peña",        "carmen.pena@correo.com",    "Distrito Nacional", new(2019, 11, 20)),
        new(4,  "00100000004", "José Fernández",     "jose.fernandez@correo.com", "La Romana",         new(2022, 2, 10)),
        new(5,  "00100000005", "María Gómez",        "maria.gomez@correo.com",    "Santiago",          new(2023, 5, 5)),
        new(6,  "00100000006", "Pedro Almonte",      null,                        "La Altagracia",     new(2024, 1, 12)),
        new(7,  "00100000007", "Rosa Castillo",      "rosa.castillo@correo.com",  "Distrito Nacional", new(2018, 8, 30)),
        new(8,  "00100000008", "Juan Pérez",         "juan.perez@correo.com",     "Santiago",          new(2025, 6, 18)),
        new(9,  "00100000009", "Yolanda Núñez",      "yolanda.nunez@correo.com",  "La Romana",         new(2021, 9, 9)),
        new(10, "00100000010", "Rafael Díaz",        "rafael.diaz@correo.com",    "Distrito Nacional", new(2026, 1, 20)),
        new(11, "00100000011", "Ana María Martínez", "ana.martinez@correo.com",   "Distrito Nacional", new(2023, 10, 10)),
        new(12, "00100000012", "Luisa Sánchez",      "luisa.sanchez@correo.com",  "La Altagracia",     new(2026, 2, 14)),
    ];

    public static readonly IReadOnlyList<Cuenta> Cuentas =
    [
        new(1,  "1000000001", 1,  TipoCuenta.Ahorro,    "DOP",  34_000.00m, EstadoCuenta.Activa),
        new(2,  "1000000002", 1,  TipoCuenta.Corriente, "DOP",  67_500.00m, EstadoCuenta.Activa),
        new(3,  "1000000003", 1,  TipoCuenta.Ahorro,    "USD",   2_200.00m, EstadoCuenta.Activa),
        new(4,  "1000000004", 2,  TipoCuenta.Ahorro,    "DOP",  25_000.00m, EstadoCuenta.Activa),
        new(5,  "1000000005", 3,  TipoCuenta.Corriente, "DOP", 175_000.00m, EstadoCuenta.Activa),
        new(6,  "1000000006", 3,  TipoCuenta.Ahorro,    "DOP",   8_000.00m, EstadoCuenta.Inactiva),
        new(7,  "1000000007", 4,  TipoCuenta.Ahorro,    "DOP",  29_000.00m, EstadoCuenta.Activa),
        new(8,  "1000000008", 5,  TipoCuenta.Ahorro,    "DOP",  19_000.00m, EstadoCuenta.Activa),
        new(9,  "1000000009", 5,  TipoCuenta.Corriente, "USD",   2_800.00m, EstadoCuenta.Activa),
        new(10, "1000000010", 6,  TipoCuenta.Ahorro,    "DOP",   8_000.00m, EstadoCuenta.Activa),
        new(11, "1000000011", 7,  TipoCuenta.Corriente, "DOP", 190_000.00m, EstadoCuenta.Activa),
        new(12, "1000000012", 8,  TipoCuenta.Ahorro,    "DOP",  16_500.00m, EstadoCuenta.Activa),
        new(13, "1000000013", 9,  TipoCuenta.Ahorro,    "DOP",       0.00m, EstadoCuenta.Cerrada),
        new(14, "1000000014", 11, TipoCuenta.Ahorro,    "DOP",       0.00m, EstadoCuenta.Activa),
        new(15, "1000000015", 12, TipoCuenta.Ahorro,    "DOP",  15_500.00m, EstadoCuenta.Activa),
    ];

    private const TipoTransaccion Dep = TipoTransaccion.Deposito;
    private const TipoTransaccion Ret = TipoTransaccion.Retiro;
    private const TipoTransaccion Env = TipoTransaccion.TransferenciaEnviada;
    private const TipoTransaccion Rec = TipoTransaccion.TransferenciaRecibida;

    private static Transaccion T(int id, int cuentaId, TipoTransaccion tipo, decimal monto, string fecha, string descripcion) =>
        new(id, cuentaId, tipo, monto, DateTime.Parse(fecha, System.Globalization.CultureInfo.InvariantCulture), descripcion);

    public static readonly IReadOnlyList<Transaccion> Transacciones =
    [
        // Enero 2026
        T(1,  1,  Dep,  50_000m, "2026-01-02 09:15", "Depósito inicial"),
        T(2,  2,  Dep,  30_000m, "2026-01-02 10:00", "Depósito inicial"),
        T(3,  3,  Dep,   2_500m, "2026-01-03 11:30", "Depósito en dólares"),
        T(4,  4,  Dep,  15_000m, "2026-01-05 08:45", "Depósito inicial"),
        T(5,  5,  Dep, 120_000m, "2026-01-05 14:20", "Depósito de nómina"),
        T(6,  6,  Dep,   8_000m, "2026-01-06 09:00", "Depósito"),
        T(7,  7,  Dep,  22_000m, "2026-01-08 16:10", "Depósito inicial"),
        T(8,  8,  Dep,  18_000m, "2026-01-09 12:00", "Depósito inicial"),
        T(9,  9,  Dep,   4_000m, "2026-01-10 10:30", "Depósito en dólares"),
        T(10, 10, Dep,   9_500m, "2026-01-12 15:45", "Depósito inicial"),
        T(11, 11, Dep, 250_000m, "2026-01-15 09:30", "Venta de vehículo"),
        T(12, 12, Dep,   7_000m, "2026-01-20 11:00", "Depósito inicial"),
        T(13, 1,  Ret,   5_000m, "2026-01-20 18:00", "Cajero automático"),
        T(14, 1,  Env,  10_000m, "2026-01-22 09:00", "Pago a Luis"),
        T(15, 4,  Rec,  10_000m, "2026-01-22 09:00", "Pago a Luis"),
        T(16, 5,  Ret,  20_000m, "2026-01-25 13:00", "Pago de alquiler"),
        T(17, 4,  Dep,   3_000m, "2026-01-28 10:00", "Depósito en ventanilla"),
        T(18, 4,  Dep,   3_000m, "2026-01-28 10:00", "Depósito en ventanilla"),   // duplicado
        T(19, 11, Ret,  40_000m, "2026-01-30 12:00", "Pago de tarjeta"),
        // Febrero 2026
        T(20, 1,  Dep,  12_000m, "2026-02-01 09:00", "Nómina"),
        T(21, 2,  Ret,   7_500m, "2026-02-03 17:30", "Pago de servicios"),
        T(22, 5,  Dep,  60_000m, "2026-02-05 14:00", "Depósito de nómina"),
        T(23, 7,  Ret,   2_000m, "2026-02-07 08:30", "Cajero automático"),
        T(24, 8,  Dep,   5_000m, "2026-02-10 12:15", "Depósito"),
        T(25, 10, Ret,   1_500m, "2026-02-11 19:00", "Compra en comercio"),
        T(26, 11, Dep,  35_000m, "2026-02-14 10:45", "Depósito"),
        T(27, 15, Dep,  20_000m, "2026-02-14 16:00", "Depósito inicial"),
        T(28, 12, Dep,   3_000m, "2026-02-15 11:00", "Depósito"),
        T(29, 3,  Ret,     300m, "2026-02-18 09:20", "Retiro en dólares"),
        T(30, 5,  Env,  45_000m, "2026-02-20 15:00", "Pago de mercancía"),
        T(31, 11, Rec,  45_000m, "2026-02-20 15:00", "Pago de mercancía"),
        T(32, 8,  Env,   4_000m, "2026-02-25 10:10", "Préstamo a Juan"),
        T(33, 12, Rec,   4_000m, "2026-02-25 10:10", "Préstamo a Juan"),
        // Marzo 2026
        T(34, 1,  Ret,   8_000m, "2026-03-01 18:30", "Cajero automático"),
        T(35, 2,  Dep,  15_000m, "2026-03-02 09:00", "Depósito"),
        T(36, 4,  Ret,   6_000m, "2026-03-04 13:30", "Pago de préstamo"),
        T(37, 5,  Dep,  60_000m, "2026-03-05 14:00", "Depósito de nómina"),
        T(38, 7,  Dep,   9_000m, "2026-03-08 10:00", "Depósito"),
        T(39, 9,  Ret,   1_200m, "2026-03-10 11:30", "Pago en dólares"),
        T(40, 11, Ret,  75_000m, "2026-03-12 12:00", "Inicial de apartamento"),
        T(41, 12, Dep,   2_500m, "2026-03-15 11:00", "Depósito"),
        T(42, 15, Ret,   4_500m, "2026-03-18 17:45", "Compra en comercio"),
        T(43, 11, Env,  25_000m, "2026-03-20 09:40", "Pago de servicios"),
        T(44, 2,  Rec,  25_000m, "2026-03-20 09:40", "Pago de servicios"),
        T(45, 1,  Env,   5_000m, "2026-03-25 16:00", "Ahorro programado"),
        T(46, 2,  Rec,   5_000m, "2026-03-25 16:00", "Ahorro programado"),
    ];
}
