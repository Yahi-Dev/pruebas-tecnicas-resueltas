// PARA USAR ESTE ARCHIVO
// Qué hace: consulta de cuentas y depósitos. Al depositar avisa por HTTP a Notificaciones (SMS)
//           y publica el movimiento en la cola (correo). Si algo de eso falla, el depósito NO se pierde:
//           se informa en la respuesta y queda en el log con el CorrelationId.
// Dónde va: Cuentas.Api/Controllers/
// Depende de: RepositorioCuentas, ClienteNotificaciones, IPublicadorMensajes.
// Registrar: nada (MapControllers).

using Compartido;
using Cuentas.Api.Datos;
using Cuentas.Api.Mensajeria;
using Cuentas.Api.Notificaciones;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Controllers;

[ApiController]
[Route("api/cuentas")]
public class CuentasController : ControllerBase
{
    private readonly RepositorioCuentas _repositorio;
    private readonly ClienteNotificaciones _notificaciones;
    private readonly IPublicadorMensajes _publicador;
    private readonly ILogger<CuentasController> _logger;

    public CuentasController(
        RepositorioCuentas repositorio,
        ClienteNotificaciones notificaciones,
        IPublicadorMensajes publicador,
        ILogger<CuentasController> logger)
    {
        _repositorio = repositorio;
        _notificaciones = notificaciones;
        _publicador = publicador;
        _logger = logger;
    }

    [HttpGet("{numero}")]
    public IActionResult Obtener(string numero)
    {
        var saldo = _repositorio.ObtenerSaldo(numero);
        return saldo is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: $"No existe la cuenta {numero}.")
            : Ok(new { numero, saldo });
    }

    [HttpPost("{numero}/depositos")]
    public async Task<ActionResult<DepositoRespuesta>> Depositar(string numero, DepositoSolicitud solicitud)
    {
        if (solicitud.Monto <= 0)
        {
            ModelState.AddModelError(nameof(solicitud.Monto), "El monto debe ser mayor que cero.");
            return ValidationProblem(ModelState);
        }

        var saldoNuevo = _repositorio.Depositar(numero, solicitud.Monto);
        if (saldoNuevo is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: $"No existe la cuenta {numero}.");

        _logger.LogInformation("Depósito de {Monto} en la cuenta {Cuenta}. Saldo nuevo {Saldo}",
            solicitud.Monto, numero, saldoNuevo);

        // OJO: el depósito ya está hecho. Lo que sigue son avisos: si fallan se informa, no se revierte nada.
        // No se pasa el CancellationToken de la petición: si el cliente se desconecta, el aviso igual debe salir.
        var smsEnviado = await _notificaciones.EnviarSmsAsync(
            new NotificacionSolicitud(numero, $"Depósito de {solicitud.Monto:N2} recibido."));

        var correoEncolado = true;
        try
        {
            await _publicador.PublicarAsync(new MovimientoRealizado(
                Guid.NewGuid(), numero, "Deposito", solicitud.Monto, saldoNuevo.Value, DateTime.UtcNow,
                HttpContext.ObtenerCorrelationId()));
        }
        catch (Exception ex)
        {
            // En producción esto se resuelve con el patrón Outbox (ver README).
            correoEncolado = false;
            _logger.LogError(ex, "No se pudo publicar el movimiento de la cuenta {Cuenta}", numero);
        }

        return Ok(new DepositoRespuesta(numero, saldoNuevo.Value, smsEnviado, correoEncolado));
    }
}

public record DepositoSolicitud(decimal Monto);

public record DepositoRespuesta(string Numero, decimal Saldo, bool SmsEnviado, bool CorreoEncolado);
