// PARA USAR ESTE ARCHIVO
// Qué hace: arranque de la API de cuentas con lo necesario para producción: Serilog, Options validadas,
//           ProblemDetails, caché, versionado + Swagger, CORS, rate limiting y health checks. Puerto 5090.
// Dónde va: src/Cuentas.Api/Program.cs
// Depende de: Configuracion/ExtensionesServicios.cs, Infrastructure/BaseDeDatosExtensions.cs,
//             Configuracion/GlobalExceptionHandler.cs y Configuracion/RespuestaHealthCheck.cs.

using System.Diagnostics;
using System.Text.Json.Serialization;
using Cuentas.Api.Application.Cuentas;
using Cuentas.Api.Configuracion;
using Cuentas.Api.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

// PASO 1: Serilog lee todo de appsettings.json → "Serilog" (consola + archivo rotativo en logs/).
// OJO: no uses CreateBootstrapLogger(); rompe cuando los tests levantan varias WebApplicationFactory.
builder.Host.UseSerilog((contexto, servicios, logger) => logger
    .ReadFrom.Configuration(contexto.Configuration)
    .ReadFrom.Services(servicios)
    .Enrich.FromLogContext());

// PASO 2: Options pattern validado al arrancar (Paginacion, Cache, RateLimit y Cors).
builder.Services.AddOpcionesValidadas(builder.Configuration);

// PASO 3: base de datos (Sqlite o SqlServer según Database:Provider), caché en memoria y servicio.
builder.Services.AddBaseDeDatos(builder.Configuration);
builder.Services.AddMemoryCache();
// SIN ESTO NO FUNCIONA: sin esta línea sale "Unable to resolve service for type '...ICuentaService'".
builder.Services.AddScoped<ICuentaService, CuentaService>();

// PASO 4: controllers con enums como texto ("Ahorro") y errores de validación con nombres camelCase.
builder.Services
    .AddControllers(opciones => opciones.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    .AddJsonOptions(opciones => opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// PASO 5: ProblemDetails para TODOS los errores (400, 404, 409, 429, 500) con traceId para buscarlo en los logs.
builder.Services.AddProblemDetails(opciones => opciones.CustomizeProblemDetails = contexto =>
{
    contexto.ProblemDetails.Instance ??= contexto.HttpContext.Request.Path;
    contexto.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier);
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// PASO 6: versionado + Swagger, CORS, rate limiting y health checks.
builder.Services.AddVersionadoConSwagger();
builder.Services.AddCorsFrontends();
builder.Services.AddRateLimitingPorIp();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("base-de-datos", tags: ["ready"]);

var app = builder.Build();

// PASO 7: crea la BD si no existe y siembra cuentas de ejemplo (Database:SembrarDatos).
await app.InicializarBaseDeDatosAsync();

// PASO 8: middlewares. OJO: el orden importa (log → errores → CORS → rate limiting → endpoints).
app.UseSerilogRequestLogging(opciones => opciones.GetLevel = (http, _, error) =>
    error is not null || http.Response.StatusCode >= 500 ? LogEventLevel.Error
    : http.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose // los health checks no llenan el log
    : LogEventLevel.Information);
app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 sin cuerpo (ruta inexistente) también salen como ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(opciones =>
    {
        foreach (var descripcion in app.DescribeApiVersions())
            opciones.SwaggerEndpoint($"/swagger/{descripcion.GroupName}/swagger.json", descripcion.GroupName.ToUpperInvariant());
    });
}

app.UseCors(CorsOrigenesOptions.Politica);
app.UseRateLimiter();

// PASO 9: endpoints. El rate limiting aplica a los controllers; los health checks quedan libres.
app.MapControllers().RequireRateLimiting(RateLimitOptions.Politica);
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false, // vivo: solo confirma que el proceso responde
    ResponseWriter = RespuestaHealthCheck.EscribirJsonAsync
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"), // listo: incluye la conexión a la BD
    ResponseWriter = RespuestaHealthCheck.EscribirJsonAsync
});

app.Run();

// SIN ESTO NO FUNCIONA: WebApplicationFactory<Program> en los tests necesita que Program sea público
// (si falta: "'Program' is inaccessible due to its protection level").
public partial class Program { }
