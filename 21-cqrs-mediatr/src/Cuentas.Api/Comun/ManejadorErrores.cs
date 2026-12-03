// PARA USAR ESTE ARCHIVO
// Qué hace: convierte las excepciones que salen de MediatR en respuestas ProblemDetails:
//           ValidationException -> 400 con los errores por campo, NoEncontradoException -> 404,
//           ReglaDeNegocioException -> 422 y cualquier otra -> 500 sin detalles internos.
// Dónde va: Comun/
// Registrar: builder.Services.AddProblemDetails(); builder.Services.AddExceptionHandler<ManejadorErrores>();
//            app.UseExceptionHandler();

using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Api.Comun;

public class ManejadorErrores(IProblemDetailsService problemDetails, ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails respuesta = exception switch
        {
            // Mismo formato que [ApiController]: { "errors": { "Titular": ["..."] } }.
            ValidationException validacion => new ValidationProblemDetails(validacion.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Los datos enviados no son válidos."
            },
            NoEncontradoException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "No encontrado.",
                Detail = exception.Message
            },
            ReglaDeNegocioException => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "La operación no se puede realizar.",
                Detail = exception.Message
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado.",
                Detail = "Intenta de nuevo. Si el problema sigue, reporta el traceId."
            }
        };

        if (respuesta.Status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = respuesta.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = respuesta,
            Exception = exception
        });
    }
}
