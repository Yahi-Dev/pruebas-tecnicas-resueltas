// PARA USAR ESTE ARCHIVO
// Qué hace: convierte las excepciones en ProblemDetails. Cualquier ExcepcionDeDominio -> 422 con su "codigo"
//           (saldo-insuficiente, cuenta-bloqueada, moneda-distinta...), NoEncontradoException -> 404, el resto -> 500.
// Por qué un solo caso para el dominio: las reglas nuevas heredan de ExcepcionDeDominio y salen bien sin tocar esto.
// Registrar: builder.Services.AddProblemDetails(...); builder.Services.AddExceptionHandler<ManejadorErrores>();
//            app.UseExceptionHandler();

using Banca.Api.Aplicacion;
using Banca.Domain.Comun;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Banca.Api.Errores;

public class ManejadorErrores(IProblemDetailsService problemDetails, ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var respuesta = exception switch
        {
            ExcepcionDeDominio regla => new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "La operación no se puede realizar.",
                Detail = regla.Message,
                Extensions = { ["codigo"] = regla.Codigo }
            },
            NoEncontradoException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "No encontrado.",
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
