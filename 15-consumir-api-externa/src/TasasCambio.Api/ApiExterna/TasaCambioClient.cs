// PARA USAR ESTE ARCHIVO
// Qué hace: cliente tipado de la API externa de tasas: arma la URL, llama, deserializa el JSON con System.Text.Json,
//           lo pasa a nuestro TasasDto y convierte cada falla (conexión, timeout, circuito abierto, JSON inválido)
//           en ApiExternaException, dejando el detalle en el log.
// Dónde va: ApiExterna/
// Depende de: HttpClient (lo crea IHttpClientFactory ya configurado), RespuestaTasasExterna, ApiExternaException, TasasDto.
// Registrar: services.AddHttpClient<ITasaCambioClient, TasaCambioClient>(...) -> ya está en RegistroTasasCambio.cs.
// OJO: nunca "new HttpClient()" por llamada ni el cliente tipado dentro de un singleton: el factory recicla los
//      handlers (sockets y DNS) y eso se pierde.

using System.Globalization;
using System.Text.Json;
using Polly.CircuitBreaker;
using Polly.Timeout;
using TasasCambio.Api.Tasas;

namespace TasasCambio.Api.ApiExterna;

public sealed class TasaCambioClient : ITasaCambioClient
{
    private readonly HttpClient _http;
    private readonly ILogger<TasaCambioClient> _logger;

    public TasaCambioClient(HttpClient http, ILogger<TasaCambioClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<TasasDto?> ObtenerTasasAsync(string monedaBase, CancellationToken ct = default)
    {
        // CAMBIA AQUÍ: la ruta del endpoint externo. OJO: sin "/" al inicio, se suma a la BaseAddress (.../v6/latest/USD).
        var ruta = $"latest/{Uri.EscapeDataString(monedaBase.Trim().ToUpperInvariant())}";

        try
        {
            // PASO 1: llamar. Reintentos, circuit breaker y timeout por intento ocurren DENTRO de esta línea
            // (los agrega AddResilienceHandler en RegistroTasasCambio.cs); aquí llega el resultado final.
            using var respuesta = await _http.GetAsync(ruta, ct);

            // PASO 2: un código de error que siguió después de todos los reintentos.
            if (!respuesta.IsSuccessStatusCode)
            {
                _logger.LogWarning("La API de tasas respondió {StatusCode} en {Ruta}", (int)respuesta.StatusCode, ruta);
                throw new ApiExternaException(StatusCodes.Status502BadGateway,
                    $"La API de tasas respondió {(int)respuesta.StatusCode} después de reintentar.");
            }

            // PASO 3: deserializar. Si el cuerpo no es JSON válido lanza JsonException (se atrapa abajo).
            await using var cuerpo = await respuesta.Content.ReadAsStreamAsync(ct);
            var datos = await JsonSerializer.DeserializeAsync<RespuestaTasasExterna>(cuerpo, cancellationToken: ct);

            // PASO 4: la API avisa errores DENTRO de un 200. "unsupported-code" = la moneda no existe -> null (404).
            if (datos is { Resultado: "error", TipoError: "unsupported-code" })
                return null;

            if (datos is not { Resultado: "success", MonedaBase: not null, Tasas: not null })
            {
                _logger.LogWarning("Respuesta inesperada de la API de tasas en {Ruta}: {TipoError}", ruta, datos?.TipoError);
                throw new ApiExternaException(StatusCodes.Status502BadGateway, "La API de tasas devolvió una respuesta incompleta.");
            }

            // PASO 5: pasar al DTO propio. El resto de la app no conoce el formato externo.
            return new TasasDto(datos.MonedaBase, LeerFechaUtc(datos.ActualizadoUtc), datos.Tasas);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON inválido de la API de tasas en {Ruta}", ruta);
            throw new ApiExternaException(StatusCodes.Status502BadGateway, "La API de tasas devolvió un JSON inválido.", ex);
        }
        catch (HttpRequestException ex)
        {
            // Servidor apagado, DNS, conexión rechazada... (ya se reintentó).
            _logger.LogError(ex, "No se pudo conectar con la API de tasas en {Ruta}", ruta);
            throw new ApiExternaException(StatusCodes.Status502BadGateway, "No se pudo conectar con la API de tasas.", ex);
        }
        catch (BrokenCircuitException ex)
        {
            // Circuito abierto: Polly ni siquiera llamó; falla al instante para no castigar a una API caída.
            _logger.LogWarning("Circuito abierto: se pausaron las llamadas a la API de tasas ({Ruta})", ruta);
            throw new ApiExternaException(StatusCodes.Status503ServiceUnavailable,
                "La API de tasas está fallando seguido; se pausaron las llamadas unos segundos.", ex);
        }
        catch (TimeoutRejectedException ex)
        {
            // Timeout por intento de Polly en TODOS los intentos.
            _logger.LogWarning("La API de tasas no respondió a tiempo en ningún intento ({Ruta})", ruta);
            throw new ApiExternaException(StatusCodes.Status504GatewayTimeout, "La API de tasas tardó demasiado en responder.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            // HttpClient.Timeout (TimeoutSegundos): se acabó el tiempo total.
            // OJO: si ct SÍ está cancelado, el que se fue es nuestro cliente (cerró la pestaña): no es error de la API externa.
            _logger.LogWarning("Se agotó el tiempo total ({Timeout}) llamando a la API de tasas ({Ruta})", _http.Timeout, ruta);
            throw new ApiExternaException(StatusCodes.Status504GatewayTimeout, "La API de tasas tardó demasiado en responder.", ex);
        }
    }

    // "Thu, 03 Dec 2026 00:02:31 +0000" -> DateTime en UTC. Si no se puede leer, se usa la hora actual.
    private static DateTime LeerFechaUtc(string? valor) =>
        DateTimeOffset.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var fecha)
            ? fecha.UtcDateTime
            : DateTime.UtcNow;
}
