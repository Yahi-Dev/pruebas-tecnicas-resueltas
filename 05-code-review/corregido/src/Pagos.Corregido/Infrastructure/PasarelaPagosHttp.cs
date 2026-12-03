using System.Net.Http.Json;
using Pagos.Corregido.Application;

namespace Pagos.Corregido.Infrastructure;

// PARA USAR ESTE ARCHIVO
// Qué hace: cliente HTTP tipado hacia la pasarela: async, con timeout, API key desde configuración y header Idempotency-Key.
// Dónde va: Infrastructure/
// Depende de: IPasarelaPagos, SolicitudCobro, RespuestaCobro, PasarelaOptions (sección "Pasarela").
// Registrar: builder.Services.AddHttpClient<IPasarelaPagos, PasarelaPagosHttp>(...); (ya está dentro de AddPagos)
public sealed class PasarelaOptions
{
    public const string Seccion = "Pasarela";

    // CAMBIA AQUÍ: URL de tu pasarela. Termina en "/" para que "v1/cargos" se pegue bien.
    public string UrlBase { get; set; } = string.Empty;

    // OJO: la API key va en user-secrets (desarrollo) o en variable de entorno / Key Vault (producción). Nunca en código ni en git.
    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSegundos { get; set; } = 15;
}

public sealed class PasarelaPagosHttp : IPasarelaPagos
{
    // En ISO 8583 el código de respuesta "00" significa "aprobada".
    private const string CodigoAprobado = "00";

    // CAMBIA AQUÍ: moneda del cobro.
    private const string Moneda = "DOP";

    private readonly HttpClient _http;

    public PasarelaPagosHttp(HttpClient http) => _http = http;

    public async Task<RespuestaCobro> CobrarAsync(SolicitudCobro cobro, CancellationToken ct)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "v1/cargos")
        {
            Content = JsonContent.Create(new
            {
                tarjeta = cobro.NumeroTarjeta,
                cvv = cobro.Cvv,
                vencimiento = cobro.Vencimiento,
                monto = cobro.Total,
                moneda = Moneda,
                referencia = cobro.ClaveIdempotencia
            })
        };

        // SIN ESTO NO FUNCIONA la idempotencia: no sale ningún error, sale un doble cargo cuando el cliente reintenta.
        peticion.Headers.Add("Idempotency-Key", cobro.ClaveIdempotencia);

        using var respuesta = await _http.SendAsync(peticion, ct);

        // OJO: un 5xx o un timeout NO es "rechazado" (no sabemos si cobró). Se lanza la excepción y el cliente reintenta con la misma clave.
        respuesta.EnsureSuccessStatusCode();

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaPasarela>(ct)
            ?? throw new InvalidOperationException("La pasarela respondió sin cuerpo.");

        return cuerpo.Codigo == CodigoAprobado
            ? new RespuestaCobro(true, cuerpo.Autorizacion ?? string.Empty, string.Empty)
            : new RespuestaCobro(false, string.Empty, cuerpo.Mensaje ?? $"Rechazado con código {cuerpo.Codigo}");
    }

    // Forma del JSON de la pasarela: { "codigo": "00", "autorizacion": "A1B2C3", "mensaje": "Aprobada" }
    private sealed record RespuestaPasarela(string Codigo, string? Autorizacion, string? Mensaje);
}
