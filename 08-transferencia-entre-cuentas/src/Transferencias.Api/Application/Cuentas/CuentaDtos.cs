// PARA USAR ESTE ARCHIVO
// Qué hace: DTOs de lectura para GET api/cuentas y GET api/cuentas/{id}. No exponen el RowVersion.
// Dónde va: Application/Cuentas/
// Depende de: nada.

namespace Transferencias.Api.Application.Cuentas;

public record CuentaDto(int Id, string Numero, string Titular, decimal Saldo);

public record MovimientoDto(int Id, string Tipo, decimal Monto, DateTime FechaUtc, Guid Referencia, string? Descripcion);

public record CuentaDetalleDto(int Id, string Numero, string Titular, decimal Saldo, List<MovimientoDto> UltimosMovimientos);
