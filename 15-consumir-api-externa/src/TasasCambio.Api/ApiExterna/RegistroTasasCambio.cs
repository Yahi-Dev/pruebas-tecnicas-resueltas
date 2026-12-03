// PARA USAR ESTE ARCHIVO
// Qué hace: registra TODO lo necesario para consumir la API de tasas: Options validadas, cliente tipado con
//           BaseAddress y timeout, resiliencia (reintentos + circuit breaker + timeout por intento), caché y servicio.
// Dónde va: ApiExterna/
// Depende de: TasasApiOptions, TasaCambioClient, Tasas/TasaCambioService y el paquete Microsoft.Extensions.Http.Resilience 8.10.0.
// Registrar: builder.Services.AddTasasDeCambio(builder.Configuration); en Program.cs

using System.Net.Http.Headers;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using TasasCambio.Api.Tasas;

namespace TasasCambio.Api.ApiExterna;

public static class RegistroTasasCambio
{
    public static IServiceCollection AddTasasDeCambio(this IServiceCollection services, IConfiguration configuracion)
    {
        // PASO 1: Options. ValidateOnStart = la API no arranca si falta una URL o un número está fuera de rango.
        services.AddOptions<TasasApiOptions>()
            .Bind(configuracion.GetSection(TasasApiOptions.Seccion))
            .ValidateDataAnnotations()
            .Validate(o => o.TimeoutPorIntentoSegundos < o.TimeoutSegundos,
                "TasasApi: TimeoutPorIntentoSegundos tiene que ser menor que TimeoutSegundos.")
            .ValidateOnStart();

        // PASO 2: cliente tipado. IHttpClientFactory crea el HttpClient con esto y lo inyecta en TasaCambioClient.
        // SIN ESTO NO FUNCIONA: si falta, sale "Unable to resolve service for type '...ITasaCambioClient'".
        // OJO: el nombre interno del cliente es "ITasaCambioClient"; los tests lo usan para cambiar el handler.
        services.AddHttpClient<ITasaCambioClient, TasaCambioClient>((proveedor, http) =>
            {
                var opciones = proveedor.GetRequiredService<IOptions<TasasApiOptions>>().Value;
                // OJO: la BaseAddress tiene que terminar en "/" o se pierde el último segmento
                // (".../v6" + "latest/USD" = ".../latest/USD"). Por eso se le agrega aquí.
                http.BaseAddress = new Uri(opciones.UrlEnUso.TrimEnd('/') + "/");
                http.Timeout = TimeSpan.FromSeconds(opciones.TimeoutSegundos);
                http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            // PASO 3: resiliencia con Polly v8. El primero que se agrega envuelve a los siguientes:
            // reintento > circuit breaker > timeout por intento.
            // Versión de una línea (valores por defecto: timeout total 30 s, 3 reintentos exponenciales con jitter,
            // circuit breaker y 10 s por intento): .AddStandardResilienceHandler();
            // OJO: usa uno u otro, no los dos; y si usas el estándar deja HttpClient.Timeout más alto que 30 s.
            .AddResilienceHandler("tasas", (pipeline, contexto) =>
            {
                var opciones = contexto.ServiceProvider.GetRequiredService<IOptions<TasasApiOptions>>().Value;

                // Reintenta errores de red, 5xx, 408, 429 y timeouts por intento. Espera 0.5 s, 1 s, 2 s... (+ jitter).
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = opciones.Reintentos,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromMilliseconds(opciones.EsperaReintentoMs)
                });

                // CAMBIA AQUÍ: si en 30 s fallan al menos la mitad de 5 o más llamadas, el circuito se abre 15 s
                // y cada llamada falla al instante (BrokenCircuitException) sin tocar la API externa.
                pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = 0.5,
                    MinimumThroughput = 5,
                    SamplingDuration = TimeSpan.FromSeconds(30),
                    BreakDuration = TimeSpan.FromSeconds(15)
                });

                // Límite de cada intento: si se pasa, lanza TimeoutRejectedException y el reintento vuelve a probar.
                pipeline.AddTimeout(TimeSpan.FromSeconds(opciones.TimeoutPorIntentoSegundos));
            });

        // PASO 4: caché en memoria y el servicio que la usa.
        services.AddMemoryCache();
        services.AddScoped<ITasaCambioService, TasaCambioService>();

        return services;
    }
}
