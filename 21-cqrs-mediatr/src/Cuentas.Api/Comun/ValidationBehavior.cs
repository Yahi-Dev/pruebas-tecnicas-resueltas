// PARA USAR ESTE ARCHIVO
// Qué hace: pipeline behavior que corre los validadores de FluentValidation del request ANTES del handler. Si hay
//           errores lanza ValidationException y el handler nunca se ejecuta (ManejadorErrores responde 400).
// Dónde va: Comun/
// Registrar: cfg.AddOpenBehavior(typeof(ValidationBehavior<,>)) y builder.Services.AddValidatorsFromAssemblyContaining<Program>().
// VA CONECTADO CON: los AbstractValidator<T> de la carpeta Cuentas/.

using FluentValidation;
using MediatR;

namespace Cuentas.Api.Comun;

// IEnumerable<IValidator<TRequest>>: llegan todos los validadores registrados para ese request (cero, uno o varios).
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validadores)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var errores = new List<FluentValidation.Results.ValidationFailure>();

        // OJO: uno por uno y no con Task.WhenAll: si un validador consulta la base, dos a la vez sobre el mismo
        //      DbContext dan "A second operation was started on this context instance before a previous operation completed".
        foreach (var validador in validadores)
        {
            var resultado = await validador.ValidateAsync(request, cancellationToken);
            errores.AddRange(resultado.Errors);
        }

        if (errores.Count > 0)
            throw new ValidationException(errores);

        return await next(cancellationToken);
    }
}
