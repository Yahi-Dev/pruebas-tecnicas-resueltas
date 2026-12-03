using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pagos.Corregido.Application;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Api;

// PARA USAR ESTE ARCHIVO
// Qué hace: endpoints delgados: arma la solicitud (clave del header, cliente del token) y traduce el resultado a HTTP.
// Dónde va: Controllers/ del proyecto web.
// Depende de: IPagoService, SolicitudPago, ResultadoPago.
// Registrar: builder.Services.AddControllers(); + autenticación JWT; app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
[ApiController]
[Route("api/pagos")]
[Authorize]
public sealed class PagosController : ControllerBase
{
    // CAMBIA AQUÍ: nombre del claim donde tu token trae el id del cliente.
    private const string ClaimClienteId = "cliente_id";

    private readonly IPagoService _pagos;

    public PagosController(IPagoService pagos) => _pagos = pagos;

    [HttpPost]
    public async Task<IActionResult> Pagar(
        [FromHeader(Name = "Idempotency-Key")] string? claveIdempotencia,
        [FromBody] PagarRequest request,
        CancellationToken ct)
    {
        // OJO: el cliente sale del token, nunca del body ni de la ruta: así nadie paga ni consulta a nombre de otro.
        if (!TryObtenerClienteId(out var clienteId))
            return Forbid();

        var solicitud = new SolicitudPago(claveIdempotencia ?? string.Empty, clienteId, request.PrestamoId,
            request.NumeroTarjeta, request.Cvv, request.Vencimiento, request.TipoTarjeta, request.Monto);

        var resultado = await _pagos.ProcesarAsync(solicitud, ct);

        // Cada resultado con su código HTTP (en el PR todo era 200 OK, incluso los fallos).
        return resultado.Estado switch
        {
            EstadoPago.Aprobado => Ok(new { resultado.PagoId, resultado.CodigoAutorizacion }),
            EstadoPago.Rechazado => UnprocessableEntity(new ProblemDetails { Title = "Pago rechazado", Detail = resultado.Errores[0] }),
            _ => ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["pago"] = resultado.Errores.ToArray() }))
        };
    }

    [HttpGet("historial")]
    public async Task<IActionResult> Historial(int pagina = 1, int tamanoPagina = 20, CancellationToken ct = default)
    {
        if (!TryObtenerClienteId(out var clienteId))
            return Forbid();

        return Ok(await _pagos.ObtenerHistorialAsync(clienteId, pagina, tamanoPagina, ct));
    }

    private bool TryObtenerClienteId(out int clienteId) =>
        int.TryParse(User.FindFirst(ClaimClienteId)?.Value, out clienteId);
}

// Body del POST. La clave de idempotencia va en el header y el cliente en el token, por eso no están aquí.
public sealed record PagarRequest(int PrestamoId, string NumeroTarjeta, string Cvv, string Vencimiento, TipoTarjeta TipoTarjeta, decimal Monto);
