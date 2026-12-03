// PARA USAR ESTE ARCHIVO
// Qué hace: lo que devuelve la API, nunca la entidad: la cuenta, el detalle con sus últimos movimientos y una
//           página de resultados. El mapeo es a mano (CuentaDto.Desde o un Select), sin AutoMapper.
// Dónde va: Cuentas/

using Cuentas.Api.Datos;

namespace Cuentas.Api.Cuentas;

public sealed record CuentaDto(int Id, string Numero, string Titular, TipoCuenta Tipo, decimal Saldo)
{
    public static CuentaDto Desde(Cuenta cuenta) => new(cuenta.Id, cuenta.Numero, cuenta.Titular, cuenta.Tipo, cuenta.Saldo);
}

public sealed record MovimientoDto(DateTime Fecha, TipoMovimiento Tipo, decimal Monto, decimal SaldoDespues, string? Descripcion);

// La forma que pide la pantalla de detalle: no existe como tabla, la arma la query.
public sealed record CuentaDetalleDto(
    int Id,
    string Numero,
    string Titular,
    TipoCuenta Tipo,
    decimal Saldo,
    DateTime FechaApertura,
    IReadOnlyList<MovimientoDto> UltimosMovimientos);

public sealed record ResultadoPaginado<T>(IReadOnlyList<T> Elementos, int Total, int Pagina, int TamanoPagina);
