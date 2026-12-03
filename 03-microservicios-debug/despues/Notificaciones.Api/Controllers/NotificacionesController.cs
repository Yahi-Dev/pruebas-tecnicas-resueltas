// PARA USAR ESTE ARCHIVO
// Qué hace: endpoint HTTP que "envía" un SMS (con lentitud y fallos simulados por configuración),
//           endpoint que recibe mensajes de la cola en memoria y listado de lo enviado.
// Dónde va: Notificaciones.Api/Controllers/
// Depende de: RegistroNotificaciones, ColaEnMemoria.
// Registrar: nada (MapControllers).
// Simular fallas: dotnet run -- --Simulacion:LatenciaMs=5000   o   --Simulacion:PorcentajeFallos=70

using Compartido;
using Microsoft.AspNetCore.Mvc;
using Notificaciones.Api.Mensajeria;

namespace Notificaciones.Api.Controllers;

[ApiController]
[Route("api")]
public class NotificacionesController : ControllerBase
{
    private readonly RegistroNotificaciones _registro;
    private readonly ColaEnMemoria _cola;
    private readonly IConfiguration _configuracion;
    private readonly ILogger<NotificacionesController> _logger;

    public NotificacionesController(
        RegistroNotificaciones registro,
        ColaEnMemoria cola,
        IConfiguration configuracion,
        ILogger<NotificacionesController> logger)
    {
        _registro = registro;
        _cola = cola;
        _configuracion = configuracion;
        _logger = logger;
    }

    [HttpPost("notificaciones")]
    public async Task<IActionResult> EnviarSms(NotificacionSolicitud solicitud, CancellationToken ct)
    {
        var latencia = _configuracion.GetValue<int>("Simulacion:LatenciaMs");
        if (latencia > 0)
            await Task.Delay(latencia, ct);

        if (Random.Shared.Next(100) < _configuracion.GetValue<int>("Simulacion:PorcentajeFallos"))
        {
            _logger.LogWarning("Falla simulada al enviar SMS a la cuenta {Cuenta}", solicitud.NumeroCuenta);
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Proveedor de SMS no disponible.");
        }

        _registro.Agregar($"SMS a {solicitud.NumeroCuenta}: {solicitud.Mensaje}");
        _logger.LogInformation("SMS enviado a la cuenta {Cuenta}", solicitud.NumeroCuenta);
        return Accepted();
    }

    [HttpPost("cola/mensajes")]
    public IActionResult Encolar(MovimientoRealizado mensaje)
    {
        _cola.Encolar(mensaje);
        return Accepted();
    }

    [HttpGet("notificaciones/enviadas")]
    public IActionResult Enviadas() => Ok(_registro.Todas());
}
