// PARA USAR ESTE ARCHIVO
// Qué hace: lo que entra (CrearTransferenciaDto) y lo que sale (ComprobanteDto) de POST api/transferencias.
// Dónde va: Application/Transferencias/
// Depende de: nada.

namespace Transferencias.Api.Application.Transferencias;

// Body JSON: { "cuentaOrigenId": 1, "cuentaDestinoId": 2, "monto": 1500.00, "descripcion": "Pago de alquiler" }
public record CrearTransferenciaDto(int CuentaOrigenId, int CuentaDestinoId, decimal Monto, string? Descripcion);

// OJO: se devuelve el saldo de la cuenta origen (es del cliente que transfiere), nunca el de la cuenta destino.
public record ComprobanteDto(
    Guid Referencia,
    string CuentaOrigen,
    string CuentaDestino,
    decimal Monto,
    string? Descripcion,
    DateTime FechaUtc,
    decimal SaldoDisponibleOrigen);
