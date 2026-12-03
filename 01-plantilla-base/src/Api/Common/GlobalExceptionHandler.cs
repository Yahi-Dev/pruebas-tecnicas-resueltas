// PARA USAR ESTE ARCHIVO
// Qué hace: atrapa cualquier excepción no controlada, la registra en el log y responde 500 con ProblemDetails
//           (sin stack trace hacia el cliente).
// Dónde va: src/Api/Common/
// Depende de: nada propio.
// Registrar: en Program.cs -> builder.Services.AddProblemDetails();
//                             builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
//                             app.UseExceptionHandler();

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Common;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetails;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails)
    {
        _logger = logger;
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // OJO: aquí queda el stack trace completo en el log; al cliente solo le llega un mensaje genérico y el traceId.
        _logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado.",
                Detail = "Intenta de nuevo. Si el problema sigue, reporta el traceId."
            }
        });
    }
}
