// PARA USAR ESTE ARCHIVO
// Qué hace: agrupa el registro de Options validadas, CORS, rate limiting y versionado + Swagger para que
//           Program.cs quede corto. Cada método se puede copiar suelto.
// Dónde va: Configuracion/
// Depende de: Opciones.cs, ConfigurarSwaggerOptions.cs y los paquetes Asp.Versioning.Mvc(.ApiExplorer) 8.1.0
//             y Swashbuckle.AspNetCore 6.9.0.
// Registrar: llama cada Add... desde Program.cs (PASO 2 y PASO 6).

using System.Threading.RateLimiting;
using Asp.Versioning;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Cuentas.Api.Configuracion;

public static class ExtensionesServicios
{
    public static IServiceCollection AddOpcionesValidadas(this IServiceCollection services, IConfiguration configuracion)
    {
        // OJO: sin Bind(...) las opciones se quedan con los valores por defecto de la clase e ignoran appsettings.json.
        services.AddOptions<PaginacionOptions>()
            .Bind(configuracion.GetSection(PaginacionOptions.Seccion))
            .ValidateDataAnnotations()
            .Validate(o => o.TamanoPorDefecto <= o.TamanoMaximo, "Paginacion: TamanoPorDefecto no puede ser mayor que TamanoMaximo.")
            .ValidateOnStart();

        services.AddOptions<CacheOptions>()
            .Bind(configuracion.GetSection(CacheOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RateLimitOptions>()
            .Bind(configuracion.GetSection(RateLimitOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOrigenesOptions>()
            .Bind(configuracion.GetSection(CorsOrigenesOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddCorsFrontends(this IServiceCollection services)
    {
        // La política se arma con los orígenes YA validados de CorsOrigenesOptions (appsettings.json → Cors).
        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsOrigenesOptions>>((cors, origenes) =>
                cors.AddPolicy(CorsOrigenesOptions.Politica, politica => politica
                    .WithOrigins(origenes.Value.OrigenesPermitidos)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    // OJO: sin esto el navegador no deja leer Location (POST 201) ni Retry-After (429) desde JS.
                    .WithExposedHeaders("Location", "Retry-After")));

        return services;
    }

    public static IServiceCollection AddRateLimitingPorIp(this IServiceCollection services)
    {
        services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Ventana fija por IP: N peticiones cada X segundos. Se leen de RateLimitOptions en cada partición nueva.
            opciones.AddPolicy(RateLimitOptions.Politica, http =>
            {
                var limite = http.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
                // OJO: detrás de un proxy o balanceador todas las IP son la del proxy; ahí hace falta UseForwardedHeaders.
                var ip = http.Connection.RemoteIpAddress?.ToString() ?? "sin-ip";

                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limite.PermisosPorVentana,
                    Window = TimeSpan.FromSeconds(limite.VentanaSegundos),
                    QueueLimit = 0
                });
            });

            // 429 con ProblemDetails (mismo formato que los demás errores) y cabecera Retry-After.
            opciones.OnRejected = async (contexto, _) =>
            {
                var http = contexto.HttpContext;
                if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var reintentarEn))
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(reintentarEn.TotalSeconds)).ToString();

                var problemDetails = http.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Demasiadas peticiones",
                        Detail = "Superaste el límite de peticiones. Espera unos segundos y vuelve a intentar."
                    }
                });
            };
        });

        return services;
    }

    public static IServiceCollection AddVersionadoConSwagger(this IServiceCollection services)
    {
        // Versión en el segmento de la URL: api/v1/cuentas. ReportApiVersions agrega la cabecera api-supported-versions.
        services.AddApiVersioning(opciones =>
            {
                opciones.DefaultApiVersion = new ApiVersion(1, 0);
                opciones.AssumeDefaultVersionWhenUnspecified = true;
                opciones.ReportApiVersions = true;
                opciones.ApiVersionReader = new UrlSegmentApiVersionReader();
            })
            // SIN ESTO NO FUNCIONA: sin AddMvc() sale "The constraint reference 'apiVersion' could not be resolved to a type".
            .AddMvc()
            .AddApiExplorer(opciones =>
            {
                // Grupo "v1" en Swagger y la ruta ya sustituida (/api/v1/cuentas en vez de /api/v{version}/cuentas).
                opciones.GroupNameFormat = "'v'VVV";
                opciones.SubstituteApiVersionInUrl = true;
            });

        // Un documento de Swagger por versión (ver ConfigurarSwaggerOptions.cs).
        services.AddSwaggerGen();
        services.ConfigureOptions<ConfigurarSwaggerOptions>();

        return services;
    }
}
