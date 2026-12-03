// PARA USAR ESTE ARCHIVO
// Qué hace: contrato para avisar al cliente (correo o SMS). La implementación de la API es Infrastructure/NotificadorLog.cs.
// Dónde va: Application/
// Registrar: builder.Services.AddScoped<INotificador, NotificadorLog>(); en Program.cs
// OJO: esto SÍ se mockea (o se cambia por un fake): un test nunca debe mandar correos de verdad.

namespace Transferencias.Api.Application;

public record Notificacion(string Para, string Asunto, string Mensaje);

public interface INotificador
{
    Task EnviarAsync(Notificacion notificacion, CancellationToken ct = default);
}
