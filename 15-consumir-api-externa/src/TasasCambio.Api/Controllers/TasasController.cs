// PARA USAR ESTE ARCHIVO
// Qué hace: GET api/tasas/{moneda} (tasas de una moneda base, ej. USD -> DOP, EUR...) y
//           GET api/conversiones?monto=100&de=USD&a=DOP (convierte un monto).
// Dónde va: Controllers/
// Depende de: ITasaCambioService. Los 502/503/504 de la API externa los responde Errores/ApiExternaExceptionHandler.cs,
//             por eso aquí no hay try/catch.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TasasCambio.Api.Tasas;

namespace TasasCambio.Api.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
public class TasasController : ControllerBase
{
    // Código ISO 4217 de 3 letras (USD, DOP, EUR). Con [ApiController] un valor que no cumple responde 400 solo.
    private const string CodigoMoneda = "^[A-Za-z]{3}$";
    private const string MensajeMoneda = "Usa el código de 3 letras de la moneda, por ejemplo USD o DOP.";

    private readonly ITasaCambioService _servicio;

    public TasasController(ITasaCambioService servicio)
    {
        _servicio = servicio;
    }

    // GET api/tasas/USD
    [HttpGet("tasas/{moneda}")]
    [ProducesResponseType(typeof(TasasDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerTasas(
        [RegularExpression(CodigoMoneda, ErrorMessage = MensajeMoneda)] string moneda,
        CancellationToken ct)
    {
        var tasas = await _servicio.ObtenerTasasAsync(moneda, ct);
        return tasas is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Moneda no encontrada",
                detail: $"La API de tasas no reconoce la moneda '{moneda}'.")
            : Ok(tasas);
    }

    // GET api/conversiones?monto=100&de=USD&a=DOP
    [HttpGet("conversiones")]
    [ProducesResponseType(typeof(ConversionDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Convertir(
        [FromQuery, Range(0.01, 1_000_000_000, ErrorMessage = "El monto debe estar entre 0.01 y 1,000,000,000.")] decimal monto,
        [FromQuery, Required, RegularExpression(CodigoMoneda, ErrorMessage = MensajeMoneda)] string de,
        [FromQuery, Required, RegularExpression(CodigoMoneda, ErrorMessage = MensajeMoneda)] string a,
        CancellationToken ct)
    {
        var conversion = await _servicio.ConvertirAsync(monto, de, a, ct);
        return conversion is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Moneda no encontrada",
                detail: $"No hay tasa de '{de}' a '{a}'. Revisa los dos códigos.")
            : Ok(conversion);
    }
}
