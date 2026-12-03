// PARA USAR ESTE ARCHIVO
// Qué hace: Correlation ID de punta a punta.
//   - CorrelationIdMiddleware: toma el encabezado X-Correlation-Id (o crea uno), lo devuelve en la respuesta
//     y abre un scope de log para que TODAS las líneas de esa petición lleven el mismo id.
//   - CorrelationIdHandler: lo copia en las llamadas HTTP salientes hacia otro servicio.
// Dónde va: librería Compartido.
// Depende de: Microsoft.AspNetCore.App (FrameworkReference en el .csproj).
// Registrar:
//   builder.Services.AddCorrelacion();
//   app.UseCorrelacion();                                  (primero en el pipeline)
//   .AddHttpMessageHandler<CorrelationIdHandler>()         (en cada AddHttpClient)

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Compartido;

public class CorrelationIdMiddleware
{
    public const string Encabezado = "X-Correlation-Id";

    private readonly RequestDelegate _siguiente;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate siguiente, ILogger<CorrelationIdMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        var id = contexto.Request.Headers[Encabezado].FirstOrDefault();

        // OJO: viene del cliente; si es raro o muy largo se ignora para no ensuciar los logs.
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64)
            id = Guid.NewGuid().ToString("N");

        contexto.Items[Encabezado] = id;

        // OnStarting y no Headers directo: si hay una excepción, UseExceptionHandler limpia los encabezados.
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers[Encabezado] = id;
            return Task.CompletedTask;
        });

        // Con plantilla (y no un Dictionary) para que la consola muestre "CorrelationId:abc" y no el nombre del tipo.
        using (_logger.BeginScope("CorrelationId:{CorrelationId}", id))
        {
            await _siguiente(contexto);
        }
    }
}

public class CorrelationIdHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _accesor;

    // OJO: los handlers de IHttpClientFactory viven en su propio scope, no en el de la petición.
    // Por eso se lee el id con IHttpContextAccessor y no con un servicio Scoped.
    public CorrelationIdHandler(IHttpContextAccessor accesor)
    {
        _accesor = accesor;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage solicitud, CancellationToken ct)
    {
        var id = _accesor.HttpContext?.ObtenerCorrelationId();

        if (id is not null && !solicitud.Headers.Contains(CorrelationIdMiddleware.Encabezado))
            solicitud.Headers.Add(CorrelationIdMiddleware.Encabezado, id);

        return base.SendAsync(solicitud, ct);
    }
}

public static class CorrelacionExtensions
{
    public static string? ObtenerCorrelationId(this HttpContext contexto) =>
        contexto.Items[CorrelationIdMiddleware.Encabezado] as string;

    public static IServiceCollection AddCorrelacion(this IServiceCollection services)
    {
        // SIN ESTO NO FUNCIONA: sin el accessor, el handler no tiene de dónde sacar el id
        // ("Unable to resolve service for type IHttpContextAccessor").
        services.AddHttpContextAccessor();
        services.TryAddTransient<CorrelationIdHandler>();
        return services;
    }

    public static IApplicationBuilder UseCorrelacion(this IApplicationBuilder app) =>
        app.UseMiddleware<CorrelationIdMiddleware>();
}
