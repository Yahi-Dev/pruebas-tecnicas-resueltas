// PARA USAR ESTE ARCHIVO
// Qué hace: mensajes que viajan entre Cuentas y Notificaciones y la configuración de la cola.
// Dónde va: librería Compartido (la referencian los dos servicios).
// Depende de: nada.
// Registrar: ColaOptions se enlaza con builder.Services.Configure<ColaOptions>(...) en cada Program.cs.

namespace Compartido;

// CorrelationId viaja dentro del mensaje: en la cola no hay encabezados HTTP que lo lleven.
public record MovimientoRealizado(
    Guid MensajeId,
    string NumeroCuenta,
    string Tipo,
    decimal Monto,
    decimal SaldoNuevo,
    DateTime FechaUtc,
    string? CorrelationId);

public record NotificacionSolicitud(string NumeroCuenta, string Mensaje);

public class ColaOptions
{
    public const string Seccion = "Cola";

    // "Memoria" (no hace falta instalar nada) o "RabbitMq" (docker compose up -d).
    public string Tipo { get; set; } = "Memoria";

    // CAMBIA AQUÍ: en docker el host es el nombre del servicio ("rabbitmq"), no "localhost".
    public string Host { get; set; } = "localhost";
    public string Usuario { get; set; } = "guest";
    public string Clave { get; set; } = "guest";
    public string NombreCola { get; set; } = "movimientos";
}
