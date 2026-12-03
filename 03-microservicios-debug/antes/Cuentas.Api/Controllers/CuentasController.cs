// PARA USAR ESTE ARCHIVO
// Qué hace: consulta de cuentas y depósitos. Al depositar avisa por HTTP a Notificaciones (SMS)
//           y publica el movimiento en la cola (correo).
// Dónde va: Cuentas.Api/Controllers/
// Depende de: RepositorioCuentas, IHttpClientFactory, IPublicadorMensajes.
// Registrar: nada (MapControllers).

using System.Net.Http.Json;
using Contratos;
using Cuentas.Api.Datos;
using Cuentas.Api.Mensajeria;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly RepositorioCuentas _repositorio;
    private readonly IHttpClientFactory _fabricaHttp;
    private readonly IPublicadorMensajes _publicador;

    public CuentasController(RepositorioCuentas repositorio, IHttpClientFactory fabricaHttp, IPublicadorMensajes publicador)
    {
        _repositorio = repositorio;
        _fabricaHttp = fabricaHttp;
        _publicador = publicador;
    }

    [HttpGet("{numero}")]
    public IActionResult Obtener(string numero)
    {
        var saldo = _repositorio.ObtenerSaldo(numero);
        return saldo is null ? NotFound() : Ok(new { numero, saldo });
    }

    [HttpPost("{numero}/depositos")]
    public async Task<IActionResult> Depositar(string numero, DepositoSolicitud solicitud)
    {
        if (solicitud.Monto <= 0)
            return BadRequest("El monto debe ser mayor que cero.");

        var saldoNuevo = _repositorio.Depositar(numero, solicitud.Monto);
        if (saldoNuevo is null)
            return NotFound();

        try
        {
            var http = _fabricaHttp.CreateClient("notificaciones");
            var respuesta = await http.PostAsJsonAsync("/api/notificaciones",
                new NotificacionSolicitud(numero, $"Depósito de {solicitud.Monto:N2} recibido."));
            respuesta.EnsureSuccessStatusCode();
        }
        catch
        {
        }

        await _publicador.PublicarAsync(new MovimientoRealizado(
            Guid.NewGuid(), numero, "Deposito", solicitud.Monto, saldoNuevo.Value, DateTime.UtcNow));

        return Ok(new { numero, saldo = saldoNuevo });
    }
}

public record DepositoSolicitud(decimal Monto);
