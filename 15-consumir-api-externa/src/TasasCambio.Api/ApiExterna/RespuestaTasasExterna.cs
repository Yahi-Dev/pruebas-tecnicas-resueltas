// PARA USAR ESTE ARCHIVO
// Qué hace: record que calca el JSON de la API externa (https://open.er-api.com/v6/latest/USD) para
//           deserializarlo con System.Text.Json. Solo lo usa TasaCambioClient; hacia afuera sale TasasDto.
// Dónde va: ApiExterna/
// CAMBIA AQUÍ: con otra API, copia una respuesta real y crea un record por objeto, con [JsonPropertyName] por campo.

using System.Text.Json.Serialization;

namespace TasasCambio.Api.ApiExterna;

// Respuesta correcta:
//   {"result":"success","base_code":"USD","time_last_update_utc":"Thu, 03 Dec 2026 00:02:31 +0000","rates":{"USD":1,"DOP":60.5}}
// Moneda inexistente (OJO: llega con HTTP 200, no 404):
//   {"result":"error","error-type":"unsupported-code"}
// OJO: sin [JsonPropertyName] no se llenan "base_code" ni "rates": System.Text.Json compara por nombre exacto.
public sealed record RespuestaTasasExterna(
    [property: JsonPropertyName("result")] string? Resultado,
    [property: JsonPropertyName("error-type")] string? TipoError,
    [property: JsonPropertyName("base_code")] string? MonedaBase,
    [property: JsonPropertyName("time_last_update_utc")] string? ActualizadoUtc,
    [property: JsonPropertyName("rates")] Dictionary<string, decimal>? Tasas);
