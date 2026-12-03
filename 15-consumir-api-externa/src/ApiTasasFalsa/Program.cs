// PARA USAR ESTE ARCHIVO
// Qué hace: API FALSA que imita a https://open.er-api.com/v6/latest/{moneda} (mismo JSON) para trabajar sin internet.
//           Simula latencia, errores 500 y JSON roto, por query (?demoraMs=5000) o en appsettings.json ("Simulacion").
// Dónde va: src/ApiTasasFalsa/ (proyecto aparte, puerto 5151).
// Depende de: nada. TasasCambio.Api la llama cuando "TasasApi:UsarApiFalsa" = true.
// OJO: lo que cambies en "Simulacion" de appsettings.json se aplica sin reiniciar (IOptionsMonitor + reloadOnChange).

using System.Globalization;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<SimulacionOptions>(builder.Configuration.GetSection("Simulacion"));

var app = builder.Build();

// CAMBIA AQUÍ: monedas que "existen" y cuántas unidades equivalen a 1 USD (datos de ejemplo, no oficiales).
var porDolar = new Dictionary<string, decimal>
{
    ["USD"] = 1m,
    ["DOP"] = 60.50m,
    ["EUR"] = 0.92m,
    ["GBP"] = 0.79m,
    ["CAD"] = 1.38m,
    ["MXN"] = 18.20m,
    ["COP"] = 3_950m,
    ["JPY"] = 151.30m
};

app.MapGet("/v6/latest/{moneda}", async (string moneda, int? demoraMs, int? porcentajeFallos, bool? jsonInvalido,
    IOptionsMonitor<SimulacionOptions> simulacion, ILogger<Program> logger, CancellationToken ct) =>
{
    // PASO 1: cada parámetro de la query pisa al de appsettings.json.
    var config = simulacion.CurrentValue;
    var demora = demoraMs ?? config.DemoraMs;
    var fallos = porcentajeFallos ?? config.PorcentajeFallos;
    var roto = jsonInvalido ?? config.JsonInvalido;

    // PASO 2: latencia (para probar los timeouts).
    if (demora > 0)
    {
        logger.LogInformation("Simulando {Demora} ms de demora para {Moneda}", demora, moneda);
        await Task.Delay(demora, ct);
    }

    // PASO 3: fallo al azar (para probar reintentos y circuit breaker). 100 = falla siempre.
    if (Random.Shared.Next(100) < fallos)
    {
        logger.LogWarning("Simulando error 500 para {Moneda}", moneda);
        return Results.Problem("Error simulado por ApiTasasFalsa.", statusCode: StatusCodes.Status500InternalServerError);
    }

    // PASO 4: JSON cortado a la mitad (para probar el manejo de JsonException).
    if (roto)
        return Results.Text("{\"result\":\"success\",\"rates\":{\"DOP\":", "application/json");

    // PASO 5: respuesta con el mismo formato de la API real (incluido el error de moneda inexistente con 200).
    var codigo = moneda.ToUpperInvariant();
    if (!porDolar.TryGetValue(codigo, out var valorBase))
        return Results.Ok(new Dictionary<string, string> { ["result"] = "error", ["error-type"] = "unsupported-code" });

    var hoy = DateTime.UtcNow.Date;
    return Results.Ok(new
    {
        result = "success",
        provider = "ApiTasasFalsa (datos de ejemplo)",
        time_last_update_unix = new DateTimeOffset(hoy).ToUnixTimeSeconds(),
        time_last_update_utc = hoy.ToString("ddd, dd MMM yyyy HH:mm:ss '+0000'", CultureInfo.InvariantCulture),
        base_code = codigo,
        rates = porDolar.ToDictionary(par => par.Key, par => Math.Round(par.Value / valorBase, 6))
    });
});

app.Run();

// Valores por defecto de la simulación (appsettings.json -> "Simulacion").
public sealed class SimulacionOptions
{
    public int DemoraMs { get; set; }

    public int PorcentajeFallos { get; set; }

    public bool JsonInvalido { get; set; }
}
