// PARA USAR ESTE ARCHIVO
// Qué hace: lo que entra y sale de la API. La entidad y el value object no salen nunca: Dinero se aplana a monto y
//           moneda, y el mapeo es a mano (sin AutoMapper).
// Dónde va: Banca.Api/Aplicacion/

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;

namespace Banca.Api.Aplicacion;

// Entrada
public sealed record AbrirCuentaRequest(string Titular, Moneda Moneda);

public sealed record OperacionRequest(decimal Monto, Moneda Moneda, string? Concepto);

public sealed record TransferenciaRequest(string Origen, string Destino, decimal Monto, Moneda Moneda);

public sealed record BloqueoRequest(string Motivo);

// Salida
public sealed record CuentaDto(string Numero, string Titular, decimal Saldo, Moneda Moneda, EstadoCuenta Estado)
{
    public static CuentaDto Desde(Cuenta cuenta) =>
        new(cuenta.Numero, cuenta.Titular, cuenta.Saldo.Monto, cuenta.Moneda, cuenta.Estado);
}

public sealed record MovimientoDto(DateTime Fecha, TipoMovimiento Tipo, decimal Monto, decimal SaldoDespues, string Concepto);

public sealed record CuentaDetalleDto(
    string Numero,
    string Titular,
    decimal Saldo,
    Moneda Moneda,
    EstadoCuenta Estado,
    IReadOnlyList<MovimientoDto> UltimosMovimientos)
{
    // Del más nuevo al más viejo (el Id crece con cada movimiento).
    public static CuentaDetalleDto Desde(Cuenta cuenta) => new(
        cuenta.Numero, cuenta.Titular, cuenta.Saldo.Monto, cuenta.Moneda, cuenta.Estado,
        cuenta.Movimientos
            .OrderByDescending(m => m.Id)
            .Select(m => new MovimientoDto(m.Fecha, m.Tipo, m.Monto.Monto, m.SaldoDespues.Monto, m.Concepto))
            .ToList());
}

public sealed record TransferenciaDto(CuentaDto Origen, CuentaDto Destino);
