// PARA USAR ESTE ARCHIVO
// Qué hace: mensajes que viajan entre Cuentas y Notificaciones (por HTTP y por la cola).
// Dónde va: librería compartida Contratos.
// Depende de: nada.
// Registrar: nada.

namespace Contratos;

public record MovimientoRealizado(
    Guid MensajeId,
    string NumeroCuenta,
    string Tipo,
    decimal Monto,
    decimal SaldoNuevo,
    DateTime FechaUtc);

public record NotificacionSolicitud(string NumeroCuenta, string Mensaje);
