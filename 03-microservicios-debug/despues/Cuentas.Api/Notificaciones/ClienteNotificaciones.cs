// PARA USAR ESTE ARCHIVO
// Qué hace: cliente HTTP tipado hacia Notificaciones con timeout, reintentos y circuit breaker (Polly v8).
//           Si Notificaciones falla, NO tumba el depósito: devuelve false y lo deja en el log.
// Dónde va: Cuentas.Api/Notificaciones/
// Depende de: Microsoft.Extensions.Http.Resilience, Compartido (CorrelationIdHandler).
// Registrar: builder.Services.AgregarClienteNotificaciones(builder.Configuration); en Program.cs
// Configurar: sección "Servicios:Notificaciones" de appsettings.json.

using Compartido;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Cuentas.Api.Notificaciones;

public class NotificacionesOptions
{
    public const string Seccion = "Servicios:Notificaciones";

    // CAMBIA AQUÍ (o en appsettings): en docker sería http://notificaciones:8080
    // OJO: si la URL lleva ruta (http://host/notif) debe terminar en "/" o se pierde al combinar.
    public string UrlBase { get; set; } = "http://localhost:5031";

    public int Reintentos { get; set; } = 3;                                    // mínimo 1
    public TimeSpan EsperaEntreReintentos { get; set; } = TimeSpan.FromMilliseconds(300);
    public TimeSpan TimeoutPorIntento { get; set; } = TimeSpan.FromSeconds(2);
    public TimeSpan TimeoutTotal { get; set; } = TimeSpan.FromSeconds(10);

    public double CircuitoPorcentajeFallos { get; set; } = 0.5;                  // 0.5 = 50 %
    public int CircuitoMinimoLlamadas { get; set; } = 5;                         // mínimo 2
    public TimeSpan CircuitoVentana { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan CircuitoPausa { get; set; } = TimeSpan.FromSeconds(15);
}

public class ClienteNotificaciones
{
    private readonly HttpClient _http;
    private readonly ILogger<ClienteNotificaciones> _logger;

    public ClienteNotificaciones(HttpClient http, ILogger<ClienteNotificaciones> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<bool> EnviarSmsAsync(NotificacionSolicitud solicitud, CancellationToken ct = default)
    {
        try
        {
            var respuesta = await _http.PostAsJsonAsync("api/notificaciones", solicitud, ct);
            if (respuesta.IsSuccessStatusCode)
                return true;

            _logger.LogWarning("Notificaciones respondió {Estado} al enviar el SMS de la cuenta {Cuenta}",
                (int)respuesta.StatusCode, solicitud.NumeroCuenta);
            return false;
        }
        catch (BrokenCircuitException)
        {
            // Circuito abierto: ni siquiera se intenta la llamada, se falla rápido.
            _logger.LogWarning("Circuito abierto hacia Notificaciones: SMS de la cuenta {Cuenta} no enviado",
                solicitud.NumeroCuenta);
            return false;
        }
        catch (Exception ex) when (ex is TimeoutRejectedException or HttpRequestException)
        {
            _logger.LogError(ex, "No se pudo enviar el SMS de la cuenta {Cuenta} después de los reintentos",
                solicitud.NumeroCuenta);
            return false;
        }
    }
}

public static class RegistroClienteNotificaciones
{
    public static IHttpClientBuilder AgregarClienteNotificaciones(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<NotificacionesOptions>(configuracion.GetSection(NotificacionesOptions.Seccion));
        services.AddCorrelacion();

        var cliente = services
            .AddHttpClient<ClienteNotificaciones>((sp, http) =>
            {
                var opciones = sp.GetRequiredService<IOptions<NotificacionesOptions>>().Value;
                http.BaseAddress = new Uri(opciones.UrlBase);
            })
            .AddHttpMessageHandler<CorrelationIdHandler>();

        // PASO 1: el orden importa. Lo primero que se agrega es lo de AFUERA:
        // timeout total > reintentos > circuit breaker > timeout de cada intento.
        cliente.AddResilienceHandler("notificaciones", (pipeline, contexto) =>
        {
            var o = contexto.ServiceProvider.GetRequiredService<IOptions<NotificacionesOptions>>().Value;

            pipeline.AddTimeout(o.TimeoutTotal);

            // Solo reintenta errores transitorios: 5xx, 408, 429, timeouts y fallos de red. Un 400 no se reintenta.
            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = o.Reintentos,
                Delay = o.EsperaEntreReintentos,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true
            });

            pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = o.CircuitoPorcentajeFallos,
                MinimumThroughput = o.CircuitoMinimoLlamadas,
                SamplingDuration = o.CircuitoVentana,
                BreakDuration = o.CircuitoPausa
            });

            pipeline.AddTimeout(o.TimeoutPorIntento);
        });

        return cliente;
    }
}
