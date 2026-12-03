// PARA USAR ESTE ARCHIVO
// Qué hace: escribe el resultado de los health checks como JSON: { estado, duracionMs, checks: [...] }.
// Dónde va: Configuracion/
// VA CONECTADO CON: Program.cs, PASO 9 (ResponseWriter de cada MapHealthChecks).

using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Cuentas.Api.Configuracion;

public static class RespuestaHealthCheck
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static Task EscribirJsonAsync(HttpContext http, HealthReport reporte)
    {
        http.Response.ContentType = "application/json; charset=utf-8";

        var cuerpo = new
        {
            estado = reporte.Status.ToString(),
            duracionMs = Math.Round(reporte.TotalDuration.TotalMilliseconds, 2),
            checks = reporte.Entries.Select(entrada => new
            {
                nombre = entrada.Key,
                estado = entrada.Value.Status.ToString(),
                duracionMs = Math.Round(entrada.Value.Duration.TotalMilliseconds, 2),
                // OJO: no se manda el mensaje de la excepción para no exponer datos de la conexión.
                descripcion = entrada.Value.Description
            })
        };

        return http.Response.WriteAsync(JsonSerializer.Serialize(cuerpo, Json));
    }
}
