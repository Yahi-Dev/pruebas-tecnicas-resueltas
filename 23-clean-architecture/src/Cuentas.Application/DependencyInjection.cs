// PARA USAR ESTE ARCHIVO
// Qué hace: registra todo lo de la capa Application. Program.cs solo llama builder.Services.AddApplication().
// Dónde va: raíz de Cuentas.Application/
// Por qué: cada capa sabe qué tiene adentro; Program.cs no tiene que conocer cada clase.

using System.Globalization;
using Cuentas.Application.Cuentas;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cuentas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICuentaService, CuentaService>();

        // Todos los AbstractValidator<T> de este proyecto de una vez.
        services.AddValidatorsFromAssemblyContaining<AbrirCuentaValidator>();
        ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");

        // El reloj de verdad. Es de .NET (no de un paquete), así que Application lo puede usar; los tests ponen uno fijo.
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
