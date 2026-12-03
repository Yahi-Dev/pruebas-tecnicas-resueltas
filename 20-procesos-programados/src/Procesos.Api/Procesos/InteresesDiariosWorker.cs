// PARA USAR ESTE ARCHIVO
// Qué hace: BackgroundService que corre el cálculo de intereses al arrancar y después cada cierto tiempo. Si una
//           ejecución falla, lo registra y sigue: el proceso no se cae ni se lleva la API con él.
// Dónde va: Procesos/
// Depende de: ICalculadoraIntereses (scoped), RegistroEjecuciones y la sección "Procesos:Intereses" de appsettings.
// Qué registrar: AddOptions<InteresesOptions>()...ValidateOnStart() y AddHostedService<InteresesDiariosWorker>().

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Procesos.Api.Procesos;

public class InteresesOptions
{
    public const string Seccion = "Procesos:Intereses";

    // CAMBIA AQUÍ (en appsettings.json): false lo apaga sin tocar código.
    public bool Habilitado { get; set; } = true;

    // CAMBIA AQUÍ: cada cuánto corre ("00:01:00" = un minuto, "1.00:00:00" = un día).
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan Intervalo { get; set; } = TimeSpan.FromMinutes(1);
}

public class InteresesDiariosWorker(
    IServiceScopeFactory scopes,
    IOptions<InteresesOptions> opciones,
    RegistroEjecuciones registro,
    TimeProvider reloj,
    ILogger<InteresesDiariosWorker> logger) : BackgroundService
{
    public const string NombreProceso = "InteresesDiarios";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!opciones.Value.Habilitado)
        {
            logger.LogInformation("Proceso {Proceso} deshabilitado por configuración.", NombreProceso);
            return;
        }

        logger.LogInformation("Proceso {Proceso} iniciado: corre cada {Intervalo}.", NombreProceso, opciones.Value.Intervalo);

        // PeriodicTimer (.NET 6+) no se encima: si una ejecución tarda más que el intervalo, la siguiente espera.
        using var temporizador = new PeriodicTimer(opciones.Value.Intervalo, reloj);
        try
        {
            do
            {
                await EjecutarUnaVezAsync(stoppingToken);
            }
            while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // La aplicación se está apagando: no es un error.
        }

        logger.LogInformation("Proceso {Proceso} detenido.", NombreProceso);
    }

    private async Task EjecutarUnaVezAsync(CancellationToken ct)
    {
        var inicio = reloj.GetUtcNow();
        try
        {
            // SIN ESTO NO FUNCIONA: el scope. Un BackgroundService es singleton y el DbContext es scoped; pedirlo en el
            // constructor da "Cannot consume scoped service 'Procesos.Api.Datos.AppDbContext' from singleton
            // 'Microsoft.Extensions.Hosting.IHostedService'." Un scope por ejecución = un DbContext nuevo cada vez.
            await using var scope = scopes.CreateAsyncScope();
            var calculadora = scope.ServiceProvider.GetRequiredService<ICalculadoraIntereses>();

            var cuentas = await calculadora.AplicarInteresesDelDiaAsync(ct);

            logger.LogInformation("Proceso {Proceso}: intereses aplicados a {Cuentas} cuentas en {Milisegundos} ms.",
                NombreProceso, cuentas, (int)(reloj.GetUtcNow() - inicio).TotalMilliseconds);
            await registro.RegistrarAsync(NombreProceso, inicio, cuentas, error: null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;   // apagado: que lo maneje ExecuteAsync
        }
        catch (Exception ex)
        {
            // SIN ESTO NO FUNCIONA: desde .NET 6, una excepción que sale de ExecuteAsync detiene TODA la aplicación
            // (BackgroundServiceExceptionBehavior.StopHost) y el log dice "BackgroundService failed". Aquí se registra
            // y se intenta otra vez en la próxima vuelta.
            logger.LogError(ex, "Proceso {Proceso} falló; se intenta otra vez en {Intervalo}.", NombreProceso, opciones.Value.Intervalo);
            await registro.RegistrarAsync(NombreProceso, inicio, 0, ex);
        }
    }
}
