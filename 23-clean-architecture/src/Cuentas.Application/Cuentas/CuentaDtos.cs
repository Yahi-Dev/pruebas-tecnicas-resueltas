// PARA USAR ESTE ARCHIVO
// Qué hace: lo que entra y sale de los casos de uso, con el mapeo a mano desde la entidad (sin AutoMapper).
// Dónde va: Cuentas.Application/Cuentas/
// Por qué: la entidad Cuenta nunca sale por la API. Así se puede cambiar la tabla sin romper a los clientes y no se
//          expone de más (por ejemplo, todos los movimientos).

using Cuentas.Domain.Cuentas;

namespace Cuentas.Application.Cuentas;

// Entrada
public sealed record AbrirCuentaDto(string Titular, TipoCuenta Tipo, decimal DepositoInicial);

public sealed record OperacionDto(decimal Monto, string? Descripcion);

// Salida
public sealed record CuentaDto(int Id, string Numero, string Titular, TipoCuenta Tipo, decimal Saldo)
{
    public static CuentaDto Desde(Cuenta cuenta) => new(cuenta.Id, cuenta.Numero, cuenta.Titular, cuenta.Tipo, cuenta.Saldo);
}

public sealed record MovimientoDto(DateTime Fecha, TipoMovimiento Tipo, decimal Monto, decimal SaldoDespues, string? Descripcion);

public sealed record CuentaDetalleDto(
    int Id,
    string Numero,
    string Titular,
    TipoCuenta Tipo,
    decimal Saldo,
    DateTime FechaApertura,
    IReadOnlyList<MovimientoDto> UltimosMovimientos)
{
    // Del más nuevo al más viejo (el Id crece con cada movimiento).
    public static CuentaDetalleDto Desde(Cuenta cuenta) => new(
        cuenta.Id, cuenta.Numero, cuenta.Titular, cuenta.Tipo, cuenta.Saldo, cuenta.FechaApertura,
        cuenta.Movimientos
            .OrderByDescending(m => m.Id)
            .Select(m => new MovimientoDto(m.Fecha, m.Tipo, m.Monto, m.SaldoDespues, m.Descripcion))
            .ToList());
}

public sealed record PaginaDto<T>(IReadOnlyList<T> Elementos, int Total, int Pagina, int TamanoPagina);
