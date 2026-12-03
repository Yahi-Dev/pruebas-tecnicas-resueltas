// PARA USAR ESTE ARCHIVO
// Qué hace: opciones de la API externa de tasas (URL, timeouts, reintentos y caché) validadas al arrancar.
// Dónde va: ApiExterna/
// Depende de: appsettings.json -> sección "TasasApi".
// Registrar: lo hace AddTasasDeCambio (ApiExterna/RegistroTasasCambio.cs) con Bind + ValidateDataAnnotations + ValidateOnStart.
// OJO: si un valor no cumple, la API NO arranca y el error dice la propiedad (mejor que fallar en la primera llamada).

using System.ComponentModel.DataAnnotations;

namespace TasasCambio.Api.ApiExterna;

public sealed class TasasApiOptions
{
    public const string Seccion = "TasasApi";

    // CAMBIA AQUÍ (en appsettings.json): true = ApiTasasFalsa en el puerto 5151 (sin internet) | false = la API real.
    public bool UsarApiFalsa { get; set; } = true;

    [Required, Url]
    public string BaseUrl { get; set; } = "";

    [Required, Url]
    public string BaseUrlFalsa { get; set; } = "";

    // Tiempo máximo de TODA la llamada, sumando reintentos y esperas (se asigna a HttpClient.Timeout).
    [Range(1, 300)]
    public int TimeoutSegundos { get; set; } = 15;

    // Tiempo máximo de CADA intento (estrategia de timeout de Polly dentro del pipeline).
    [Range(1, 60)]
    public int TimeoutPorIntentoSegundos { get; set; } = 3;

    // OJO: Polly exige al menos 1 reintento (MaxRetryAttempts >= 1).
    [Range(1, 10)]
    public int Reintentos { get; set; } = 3;

    // Espera antes del primer reintento; después se duplica (exponencial) con un poco de azar (jitter).
    [Range(0, 60_000)]
    public int EsperaReintentoMs { get; set; } = 500;

    [Range(1, 1_440)]
    public int CacheMinutos { get; set; } = 30;

    public string UrlEnUso => UsarApiFalsa ? BaseUrlFalsa : BaseUrl;
}
