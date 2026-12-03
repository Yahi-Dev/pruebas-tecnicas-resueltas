// PARA USAR ESTE ARCHIVO
// Qué hace: convierte ErrorNegocioException en ProblemDetails con el status que toca y un "codigo" estable:
//           Validacion -> 400, NoEncontrado -> 404, ReglaDeNegocio -> 422, ServicioNoDisponible -> 503.
//           Cualquier otra excepción sigue de largo y UseExceptionHandler responde 500 sin detalles internos.
// Dónde va: Configuracion/
// Registrar: builder.Services.AddProblemDetails(); builder.Services.AddExceptionHandler<ManejadorErrores>();
//            y app.UseExceptionHandler(); en Program.cs
// VA CONECTADO CON: Application/ErrorNegocioException.cs. Los tests de integración leen "codigo" del ProblemDetails.
// OJO: en .NET 8 el ExceptionHandlerMiddleware escribe "An unhandled exception has occurred while executing the
//      request." (nivel fail) aunque este manejador atienda la excepción, o sea, cada 422 parecería un error.
//      Por eso appsettings.json apaga esa categoría y los errores inesperados se registran aquí.

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Transferencias.Api.Application;

namespace Transferencias.Api.Configuracion;

public class ManejadorErrores(IProblemDetailsService problemDetails, ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ErrorNegocioException error)
        {
            logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", httpContext.Request.Method, httpContext.Request.Path);
            return false;   // UseExceptionHandler responde 500 ProblemDetails sin detalles internos
        }

        var (status, titulo) = error.Tipo switch
        {
            TipoError.Validacion => (StatusCodes.Status400BadRequest, "Datos inválidos"),
            TipoError.NoEncontrado => (StatusCodes.Status404NotFound, "No encontrado"),
            TipoError.ReglaDeNegocio => (StatusCodes.Status422UnprocessableEntity, "Operación rechazada"),
            TipoError.ServicioNoDisponible => (StatusCodes.Status503ServiceUnavailable, "Servicio externo no disponible"),
            _ => (StatusCodes.Status500InternalServerError, "Error inesperado")
        };

        if (status == StatusCodes.Status503ServiceUnavailable)
            logger.LogWarning(error.InnerException, "Servicio externo no disponible ({Codigo})", error.Codigo);

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = titulo,
                Detail = error.Message,
                Extensions = { ["codigo"] = error.Codigo }
            }
        });
    }
}
