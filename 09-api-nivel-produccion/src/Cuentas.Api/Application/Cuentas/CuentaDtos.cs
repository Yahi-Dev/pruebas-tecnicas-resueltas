// PARA USAR ESTE ARCHIVO
// Qué hace: DTOs de entrada y salida de la API de cuentas, con sus validaciones (DataAnnotations).
// Dónde va: Application/Cuentas/
// Depende de: Domain/Cuenta.cs y Domain/TipoCuenta.cs.
// OJO: con [ApiController], si una validación falla la API responde 400 ValidationProblemDetails sola,
//      sin escribir if (!ModelState.IsValid) en el controller.

using System.ComponentModel.DataAnnotations;
using Cuentas.Api.Domain;

namespace Cuentas.Api.Application.Cuentas;

// Salida. JSON: { id, numeroCuenta, titular, tipo: "Ahorro" | "Corriente", saldo, activa, fechaCreacion }.
public sealed record CuentaDto(
    int Id,
    string NumeroCuenta,
    string Titular,
    TipoCuenta Tipo,
    decimal Saldo,
    bool Activa,
    DateTime FechaCreacion)
{
    // Mapeo manual (sin AutoMapper).
    public static CuentaDto Desde(Cuenta cuenta) => new(
        cuenta.Id, cuenta.NumeroCuenta, cuenta.Titular, cuenta.Tipo, cuenta.Saldo, cuenta.Activa, cuenta.FechaCreacion);
}

// Body del POST: { numeroCuenta, titular, tipo, saldoInicial }.
public sealed class CrearCuentaDto
{
    [Required(ErrorMessage = "El número de cuenta es obligatorio.")]
    // OJO: [0-9] y no \d, porque \d en .NET también acepta dígitos de otros alfabetos.
    [RegularExpression("^[0-9]{10}$", ErrorMessage = "El número de cuenta debe tener exactamente 10 dígitos.")]
    public string NumeroCuenta { get; set; } = string.Empty;

    [Required(ErrorMessage = "El titular es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El titular debe tener entre 3 y 100 caracteres.")]
    public string Titular { get; set; } = string.Empty;

    [EnumDataType(typeof(TipoCuenta), ErrorMessage = "El tipo debe ser Ahorro o Corriente.")]
    public TipoCuenta Tipo { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "El saldo inicial no puede ser negativo.")]
    public decimal SaldoInicial { get; set; }
}

// Body del PUT: { titular, tipo, activa }.
public sealed class ActualizarCuentaDto
{
    [Required(ErrorMessage = "El titular es obligatorio.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "El titular debe tener entre 3 y 100 caracteres.")]
    public string Titular { get; set; } = string.Empty;

    [EnumDataType(typeof(TipoCuenta), ErrorMessage = "El tipo debe ser Ahorro o Corriente.")]
    public TipoCuenta Tipo { get; set; }

    // OJO: bool? + [Required]: si el JSON no trae "activa" responde 400 en vez de desactivar la cuenta sin querer.
    [Required(ErrorMessage = "Indica si la cuenta queda activa (true o false).")]
    public bool? Activa { get; set; }
}

// Query string del GET (todo opcional): ?pagina=1&tamanoPagina=10&titular=texto&tipo=Ahorro&activa=true
public sealed class CuentaFiltro
{
    [Range(1, 1_000_000, ErrorMessage = "La página debe ser 1 o mayor.")]
    public int? Pagina { get; set; }

    // Si piden más que Paginacion:TamanoMaximo (appsettings.json), el servicio devuelve el máximo.
    [Range(1, int.MaxValue, ErrorMessage = "El tamaño de página debe ser 1 o mayor.")]
    public int? TamanoPagina { get; set; }

    public string? Titular { get; set; }

    public TipoCuenta? Tipo { get; set; }

    public bool? Activa { get; set; }
}
