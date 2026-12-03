// Notificador de la API: "manda" el correo escribiéndolo en el log.
// CAMBIA AQUÍ: en producción sería SMTP, un proveedor de correo o SMS, o una cola. La interfaz no cambia.
// Registrar: builder.Services.AddScoped<INotificador, NotificadorLog>(); en Program.cs

using Transferencias.Api.Application;

namespace Transferencias.Api.Infrastructure;

public class NotificadorLog(ILogger<NotificadorLog> logger) : INotificador
{
    public Task EnviarAsync(Notificacion notificacion, CancellationToken ct = default)
    {
        logger.LogInformation("Correo a {Para}: {Asunto}. {Mensaje}", notificacion.Para, notificacion.Asunto, notificacion.Mensaje);
        return Task.CompletedTask;
    }
}
