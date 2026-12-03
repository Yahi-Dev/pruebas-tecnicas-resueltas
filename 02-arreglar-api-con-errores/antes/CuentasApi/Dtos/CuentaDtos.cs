// PARA USAR ESTE ARCHIVO
// Qué hace: records de entrada y salida de la API (lo que viaja en el JSON, nunca las entidades).
// Dónde va: Dtos/
// Depende de: nada.
// Registrar: no hace falta.

namespace CuentasApi.Dtos;

public record TransaccionDto(int Id, string Tipo, decimal Monto, DateTime Fecha);

public record CuentaResumenDto(int Id, string Numero, decimal Saldo, string Titular, List<TransaccionDto> UltimasTransacciones);

public record CuentaDetalleDto(int Id, string Numero, decimal Saldo, string Titular);

public record MovimientoDto(decimal Monto);

public record MovimientoResultadoDto(int CuentaId, decimal Saldo);

public record SaldoUsdDto(int CuentaId, decimal SaldoDop, decimal TasaUsd, decimal SaldoUsd);

public record TasaDto(string Moneda, decimal Tasa, DateTime Fecha);
