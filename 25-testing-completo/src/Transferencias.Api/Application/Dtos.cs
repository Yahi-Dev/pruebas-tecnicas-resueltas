// PARA USAR ESTE ARCHIVO
// Qué hace: DTOs de entrada (con DataAnnotations: [ApiController] responde 400 solo) y de salida.
// Dónde va: Application/
// OJO: [Range] con double (0.01, ...) y no con int: con int, un monto enorme revienta con OverflowException (500).
// OJO: los DTOs no se mockean; en los tests se crean con new (Ayudas/DatosDePrueba.cs).

using System.ComponentModel.DataAnnotations;

namespace Transferencias.Api.Application;

public record CrearCuentaDto(
    [RegularExpression("^[0-9]{10}$", ErrorMessage = "El número de cuenta debe tener 10 dígitos.")] string NumeroCuenta,
    [StringLength(100, MinimumLength = 3)] string Titular,
    [EmailAddress] string Email,
    [Range(0.0, 10_000_000.0)] decimal SaldoInicial);

public record CuentaDto(int Id, string NumeroCuenta, string Titular, string Email, decimal Saldo);

public record CrearTransferenciaDto(
    [Range(1, int.MaxValue)] int CuentaOrigenId,
    [Range(1, int.MaxValue)] int CuentaDestinoId,
    [Range(0.01, 1_000_000.0)] decimal Monto,
    [StringLength(200)] string Concepto);

public record TransferenciaDto(int Id, int CuentaOrigenId, int CuentaDestinoId, decimal Monto, string Concepto, DateTime FechaUtc);
