// PARA USAR ESTE ARCHIVO
// Qué hace: opciones validadas del servicio de tasas y cliente HTTP tipado que consulta la tasa del dólar (pesos por 1 USD).
// Dónde va: Services/
// Depende de: TasaDto y la sección "TasaCambio" de appsettings.json.
// Registrar: AddOptions<TasaCambioOptions>()...ValidateOnStart() y AddHttpClient<ITasaCambioService, TasaCambioService>(...)
//            en Program.cs (PASO 3 y PASO 4).

using System.ComponentModel.DataAnnotations;
using CuentasApi.Dtos;

namespace CuentasApi.Services;

// OJO (error 10): antes se leía configuration["TasaCambio:Url"], pero la clave en appsettings.json es "UrlBase".
// IConfiguration devuelve null sin avisar. Con una clase de opciones el nombre sale de la propiedad (no de un string suelto)
// y con [Required, Url] + ValidateOnStart la app no arranca si el valor falta o no es una URL.
public class TasaCambioOptions
{
    // CAMBIA AQUÍ: nombre de la sección en appsettings.json.
    public const string Seccion = "TasaCambio";

    [Required, Url]
    public string UrlBase { get; set; } = string.Empty;

    [Range(1, 60)]
    public int TimeoutSegundos { get; set; } = 10;
}

public interface ITasaCambioService
{
    Task<decimal> ObtenerTasaUsdAsync(CancellationToken ct = default);
}

// OJO (error 3): antes había un "using var http = new HttpClient()" en cada llamada. Cada instancia abre su propia
// conexión y al soltarla el socket queda en TIME_WAIT; con carga se agotan los puertos. Ahora el HttpClient llega por
// constructor desde IHttpClientFactory (cliente tipado), que reutiliza y recicla los handlers.
public class TasaCambioService : ITasaCambioService
{
    private readonly HttpClient _http;

    public TasaCambioService(HttpClient http)
    {
        _http = http;
    }

    public async Task<decimal> ObtenerTasaUsdAsync(CancellationToken ct = default)
    {
        // OJO (error 8): antes todo iba dentro de try { } catch { } y devolvía 0: el saldo en dólares salía 0 y no
        // quedaba nada en el log. Aquí no se captura nada: si el servicio falla, la excepción sube y
        // CuentasController.SaldoEnDolares la registra y responde 503.
        // CAMBIA AQUÍ: ruta del servicio real (es relativa a UrlBase, sin / al inicio).
        var tasa = await _http.GetFromJsonAsync<TasaDto>("api/tasas-falsas/usd", ct);

        if (tasa is null || tasa.Tasa <= 0)
            throw new HttpRequestException("El servicio de tasas devolvió una tasa vacía o inválida.");

        return tasa.Tasa;
    }
}
