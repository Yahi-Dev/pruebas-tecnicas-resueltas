// PARA USAR ESTE ARCHIVO
// Qué hace: el trabajo de Hangfire que marca los préstamos vencidos. Se programa en Program.cs con un cron (todos los
//           días a las 00:05, hora de Santo Domingo) y también se puede encolar a mano desde la API.
// Dónde va: Procesos/
// Depende de: Hangfire.Core 1.8.25, IServicioPrestamos y RegistroEjecuciones. Hangfire lo crea con la inyección de
//             dependencias de ASP.NET Core (un scope por ejecución), por eso puede recibir servicios scoped.

using Hangfire;

namespace Procesos.Api.Procesos;

public class PrestamosVencidosJob(
    IServicioPrestamos servicio,
    RegistroEjecuciones registro,
    TimeProvider reloj,
    ILogger<PrestamosVencidosJob> logger)
{
    public const string NombreProceso = "PrestamosVencidos";
    public const string IdRecurrente = "marcar-prestamos-vencidos";

    // Si falla, Hangfire lo reintenta 3 veces (al minuto, a los 5 y a los 15) y después lo deja en "Failed" en el
    // dashboard para reintentarlo a mano.
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 60, 300, 900 })]
    public async Task EjecutarAsync(CancellationToken ct)
    {
        var inicio = reloj.GetUtcNow();
        try
        {
            var marcados = await servicio.MarcarVencidosAsync(ct);
            logger.LogInformation("Proceso {Proceso}: {Marcados} préstamos pasaron a vencidos.", NombreProceso, marcados);
            await registro.RegistrarAsync(NombreProceso, inicio, marcados, error: null);
        }
        catch (Exception ex)
        {
            await registro.RegistrarAsync(NombreProceso, inicio, 0, ex);
            // OJO: aquí SÍ se relanza, al revés que en el BackgroundService. Hangfire atrapa la excepción, marca el
            //      trabajo como fallido y lo reintenta; si se la tragara, lo daría por bueno.
            throw;
        }
    }
}
