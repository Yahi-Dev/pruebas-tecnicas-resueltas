// PARA USAR ESTE ARCHIVO
// Qué hace: hace cumplir la regla de dependencias con tests. Si alguien hace que Domain use EF Core, que Application
//           referencie a Infrastructure o que un controller reciba el DbContext, todo compila, pero estos tests fallan.
// Cómo: GetReferencedAssemblies() da los ensamblados que un proyecto usa de verdad (el compilador solo deja los que
//       se usan). No hace falta ningún paquete; NetArchTest hace lo mismo con más opciones.

using Cuentas.Api.Controllers;
using Cuentas.Application.Cuentas;
using Cuentas.Domain.Cuentas;
using Cuentas.Infrastructure.Datos;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace Cuentas.Tests.Arquitectura;

public class CapasTests
{
    // Capa, un tipo cualquiera de esa capa y lo que NO puede usar.
    public static TheoryData<string, Type, string[]> Reglas => new()
    {
        { "Domain", typeof(Cuenta), ["Cuentas.Application", "Cuentas.Infrastructure", "Cuentas.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "FluentValidation"] },
        { "Application", typeof(CuentaService), ["Cuentas.Infrastructure", "Cuentas.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore"] },
        { "Infrastructure", typeof(AppDbContext), ["Cuentas.Api", "Microsoft.AspNetCore"] },
    };

    [Theory]
    [MemberData(nameof(Reglas))]
    public void Capa_SegunLaReglaDeDependencias_NoUsaNadaDeAfuera(string capa, Type tipoDeLaCapa, string[] prohibidos)
    {
        // Arrange
        var referencias = tipoDeLaCapa.Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        // Act
        var indebidas = referencias.Where(r => prohibidos.Any(p => r.StartsWith(p, StringComparison.Ordinal))).ToList();

        // Assert
        indebidas.Should().BeEmpty("{0} no puede depender de las capas de afuera ni de sus librerías", capa);
    }

    [Fact]
    public void Controllers_Constructor_SoloRecibeServiciosDeApplication()
    {
        // Arrange
        var controllers = typeof(CuentasController).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ControllerBase)));

        // Act
        var dependencias = controllers
            .SelectMany(c => c.GetConstructors())
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType)
            .ToList();

        // Assert
        dependencias.Should().NotBeEmpty();
        dependencias.Should().OnlyContain(t => t.Namespace!.StartsWith("Cuentas.Application"),
            "un controller no recibe el DbContext ni un repositorio: llama a un caso de uso");
    }
}
