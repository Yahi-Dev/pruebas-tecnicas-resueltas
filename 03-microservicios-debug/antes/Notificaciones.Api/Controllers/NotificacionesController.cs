// PARA USAR ESTE ARCHIVO
// Qué hace: endpoint HTTP que "envía" un SMS (con lentitud y fallos simulados por configuración),
//           endpoint que recibe mensajes de la cola en memoria y listado de lo enviado.
// Dónde va: Notificaciones.Api/Controllers/
// Depende de: RegistroNotificaciones, ColaEnMemoria.
// Registrar: nada (MapControllers).

using Contratos;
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

    public NotificacionesController(RegistroNotificaciones registro, ColaEnMemoria cola, IConfiguration configuracion)
    {
        _registro = registro;
        _cola = cola;
        _configuracion = configuracion;
    }

    [HttpPost("notificaciones")]
    public async Task<IActionResult> EnviarSms(NotificacionSolicitud solicitud, CancellationToken ct)
    {
        // Simulación para reproducir timeouts y caídas: "Simulacion:LatenciaMs" y "Simulacion:PorcentajeFallos".
        var latencia = _configuracion.GetValue<int>("Simulacion:LatenciaMs");
        if (latencia > 0)
            await Task.Delay(latencia, ct);

        if (Random.Shared.Next(100) < _configuracion.GetValue<int>("Simulacion:PorcentajeFallos"))
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        _registro.Agregar($"SMS a {solicitud.NumeroCuenta}: {solicitud.Mensaje}");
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
