// PARA USAR ESTE ARCHIVO
// Qué hace: convierte las excepciones de los repositorios en respuestas ProblemDetails: 404, 409 y 422. Lo demás
//           (por ejemplo, la base caída) sigue como 500 sin detalles internos.
// Dónde va: Errores/
// Qué registrar: builder.Services.AddExceptionHandler<ManejadorErrores>(), AddProblemDetails() y app.UseExceptionHandler().

using CuentasSql.Api.Datos;
using Microsoft.AspNetCore.Diagnostics;

namespace CuentasSql.Api.Errores;

public sealed class ManejadorErrores(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken ct)
    {
        var (estado, titulo) = error switch
        {
            CuentaNoEncontradaException => (StatusCodes.Status404NotFound, "Cuenta no encontrada"),
            ConflictoException => (StatusCodes.Status409Conflict, "Conflicto con los datos"),
            OperacionRechazadaException => (StatusCodes.Status422UnprocessableEntity, "Operación rechazada"),
            _ => (0, "")
        };

        if (estado == 0)
            return false;   // no es nuestra: UseExceptionHandler responde 500

        http.Response.StatusCode = estado;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = error,
            ProblemDetails = { Status = estado, Title = titulo, Detail = error.Message }
        });
    }
}
