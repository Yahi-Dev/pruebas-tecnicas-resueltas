// PARA USAR ESTE ARCHIVO
// Qué hace: atrapa cualquier excepción no controlada, la registra en Serilog y responde 500 ProblemDetails
//           con traceId (sin mostrar el stack trace al cliente).
// Dónde va: Configuracion/
// Depende de: IProblemDetailsService (lo registra AddProblemDetails()).
// Registrar: builder.Services.AddProblemDetails(); builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
//            y app.UseExceptionHandler(); en Program.cs
// SIN ESTO NO FUNCIONA: si falta AddProblemDetails(), app.UseExceptionHandler() falla al arrancar con
//            "An error occurred when configuring the exception handler middleware".

using Microsoft.AspNetCore.Diagnostics;

namespace Cuentas.Api.Configuracion;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception excepcion, CancellationToken ct)
    {
        // El detalle completo (stack trace) va al log; al cliente solo le llega el traceId para buscarlo.
        logger.LogError(excepcion, "Error no controlado en {Metodo} {Ruta}", http.Request.Method, http.Request.Path);

        http.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = excepcion,
            ProblemDetails =
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Error interno del servidor",
                Detail = "Ocurrió un error inesperado. Comparte el traceId con soporte para revisarlo en los logs."
            }
        });
    }
}
