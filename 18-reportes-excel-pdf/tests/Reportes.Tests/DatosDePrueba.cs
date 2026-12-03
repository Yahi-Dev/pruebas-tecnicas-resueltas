using Reportes.Api.Cuentas;
using Reportes.Api.EstadosCuenta;

namespace Reportes.Tests;

// Una cuenta con pocos movimientos y montos fáciles, para saber a mano qué tiene que salir en enero de 2026:
//   saldo inicial 1,500.00 (1,000.00 de apertura + 500.00 de diciembre)
//   -200.00 -> 1,300.00 | +1,250.50 -> 2,550.50 | -300.25 -> 2,250.25
//   débitos 500.25, créditos 1,250.50, saldo final 2,250.25 (el movimiento del 1 de febrero no entra)
public static class DatosDePrueba
{
    public const int CuentaId = 7;

    public static readonly DateOnly Desde = new(2026, 1, 1);
    public static readonly DateOnly Hasta = new(2026, 1, 31);

    public static CuentasEnMemoria Repositorio() => new(
        [new Cuenta { Id = CuentaId, Numero = "9999-0001", Titular = "Cliente de Prueba", Tipo = "Ahorros", Moneda = "DOP", SaldoApertura = 1_000m }],
        [
            Movimiento(1, new DateTime(2025, 12, 20, 10, 0, 0, DateTimeKind.Utc), TipoMovimiento.Credito, 500m, "Antes del período"),
            Movimiento(2, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TipoMovimiento.Debito, 200m, "Primer instante del período"),
            Movimiento(3, new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc), TipoMovimiento.Credito, 1_250.50m, "Mitad del período"),
            Movimiento(4, new DateTime(2026, 1, 31, 23, 59, 59, DateTimeKind.Utc), TipoMovimiento.Debito, 300.25m, "Último segundo del período"),
            Movimiento(5, new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), TipoMovimiento.Debito, 99m, "Después del período")
        ]);

    public static EstadoCuenta EstadoDeEnero() =>
        new EstadoCuentaService(Repositorio()).Generar(CuentaId, Desde, Hasta)!;

    private static Movimiento Movimiento(int id, DateTime fechaUtc, TipoMovimiento tipo, decimal monto, string descripcion) => new()
    {
        Id = id,
        CuentaId = CuentaId,
        FechaUtc = fechaUtc,
        Descripcion = descripcion,
        Referencia = $"REF{id:D3}",
        Tipo = tipo,
        Monto = monto
    };
}
