// PARA USAR ESTE ARCHIVO
// Qué hace: pipeline behavior que envuelve a TODOS los Commands y Queries: registra cuál corrió, cuánto tardó, si
//           fue rechazado (validación o regla de negocio) o si falló. Así ningún handler escribe su propio log.
// Dónde va: Comun/
// Registrar: cfg.AddOpenBehavior(typeof(LoggingBehavior<,>)) dentro de AddMediatR, ANTES que ValidationBehavior.

using System.Diagnostics;
using FluentValidation;
using MediatR;

namespace Cuentas.Api.Comun;

public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // CAMBIA AQUÍ: desde cuántos milisegundos se avisa que una petición es lenta.
    private const int MilisegundosLento = 500;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var tipo = request is ICommand<TResponse> ? "Command" : "Query";
        var nombre = typeof(TRequest).Name;
        var reloj = Stopwatch.StartNew();

        try
        {
            // PASO 1: llamar al siguiente eslabón (el ValidationBehavior y después el handler).
            // OJO: en MediatR 12.5 next recibe el CancellationToken; en versiones anteriores es next() sin argumentos.
            var respuesta = await next(cancellationToken);

            if (reloj.ElapsedMilliseconds > MilisegundosLento)
                logger.LogWarning("{Tipo} {Nombre} tardó {Milisegundos} ms", tipo, nombre, reloj.ElapsedMilliseconds);
            else
                logger.LogInformation("{Tipo} {Nombre} terminó en {Milisegundos} ms", tipo, nombre, reloj.ElapsedMilliseconds);
            return respuesta;
        }
        catch (Exception ex) when (ex is ValidationException or NoEncontradoException or ReglaDeNegocioException)
        {
            // PASO 2: lo esperado (datos malos, no existe, saldo insuficiente) es Warning, sin stack trace.
            // De una validación basta con los campos: el mensaje completo ocupa varias líneas.
            var motivo = ex is ValidationException validacion
                ? "datos inválidos en " + string.Join(", ", validacion.Errors.Select(e => e.PropertyName).Distinct())
                : ex.Message;
            logger.LogWarning("{Tipo} {Nombre} rechazado en {Milisegundos} ms: {Motivo}", tipo, nombre, reloj.ElapsedMilliseconds, motivo);
            throw;
        }
        catch (Exception ex)
        {
            // PASO 3: lo inesperado es Error, con la excepción completa. Se relanza para que responda ManejadorErrores.
            // OJO: no registres el request completo ({@Request}): puede llevar cédulas, montos o contraseñas.
            logger.LogError(ex, "{Tipo} {Nombre} falló en {Milisegundos} ms", tipo, nombre, reloj.ElapsedMilliseconds);
            throw;
        }
    }
}
