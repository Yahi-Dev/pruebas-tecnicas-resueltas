using System.Globalization;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Pagos.Corregido.Application;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Infrastructure;

// PARA USAR ESTE ARCHIVO
// Qué hace: manda el comprobante por SMTP (async, con using y datos desde configuración).
// Dónde va: Infrastructure/
// Depende de: INotificador, Pago, CorreoOptions (sección "Correo").
// Registrar: builder.Services.AddScoped<INotificador, NotificadorCorreo>(); (ya está dentro de AddPagos)
public sealed class CorreoOptions
{
    public const string Seccion = "Correo";

    // CAMBIA AQUÍ: servidor, puerto y remitente de tu SMTP (en appsettings.json).
    public string Servidor { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    public string Remitente { get; set; } = string.Empty;
}

public sealed class NotificadorCorreo : INotificador
{
    private static readonly CultureInfo CulturaRd = CultureInfo.GetCultureInfo("es-DO");

    private readonly CorreoOptions _opciones;

    public NotificadorCorreo(IOptions<CorreoOptions> opciones) => _opciones = opciones.Value;

    public async Task EnviarComprobanteAsync(string email, Pago pago, CancellationToken ct)
    {
        // OJO: SmtpClient y MailMessage son IDisposable; sin using quedan conexiones abiertas.
        using var smtp = new SmtpClient(_opciones.Servidor, _opciones.Puerto) { EnableSsl = true };
        using var mensaje = new MailMessage(_opciones.Remitente, email)
        {
            Subject = "Comprobante de pago",
            // Solo los últimos 4 de la tarjeta; el monto con cultura fija para que salga igual en cualquier servidor.
            Body = $"Recibimos su pago de RD${pago.Monto.ToString("N2", CulturaRd)} con la tarjeta terminada en " +
                   $"{pago.Ultimos4Tarjeta}. Autorización: {pago.CodigoAutorizacion}."
        };

        await smtp.SendMailAsync(mensaje, ct);
    }
}
