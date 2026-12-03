// PARA USAR ESTE ARCHIVO
// Qué hace: convierte ApiExternaException en ProblemDetails con su código (502, 503 o 504). Cualquier otra
//           excepción la deja pasar y AddProblemDetails responde un 500 genérico.
// Dónde va: Errores/
// Depende de: ApiExterna/ApiExternaException.cs
// Registrar: en Program.cs -> builder.Services.AddProblemDetails();
//                             builder.Services.AddExceptionHandler<ApiExternaExceptionHandler>();
//                             app.UseExceptionHandler();

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TasasCambio.Api.ApiExterna;

namespace TasasCambio.Api.Errores;

public sealed class ApiExternaExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;

    public ApiExternaExceptionHandler(IProblemDetailsService problemDetails)
    {
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // OJO: devolver false = "no es mía", sigue el manejo por defecto (500).
        if (exception is not ApiExternaException error)
            return false;

        httpContext.Response.StatusCode = error.StatusCode;
        if (error.StatusCode == StatusCodes.Status503ServiceUnavailable)
            httpContext.Response.Headers.RetryAfter = "15"; // CAMBIA AQUÍ: igual al BreakDuration del circuit breaker

        // El detalle técnico ya quedó en el log (TasaCambioClient); al cliente le llega un mensaje claro y el traceId.
        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = error.StatusCode,
                Title = error.StatusCode switch
                {
                    StatusCodes.Status503ServiceUnavailable => "Servicio de tasas no disponible por ahora",
                    StatusCodes.Status504GatewayTimeout => "La API de tasas no respondió a tiempo",
                    _ => "Error al consultar la API de tasas"
                },
                Detail = error.Message
            }
        });
    }
}
