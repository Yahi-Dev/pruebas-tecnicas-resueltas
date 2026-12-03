// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el "después" de O. Lo importante: se agrega un tipo de cuenta NUEVO (ComisionEmpresarial,
//           definido aquí en los tests) y ComisionService lo usa sin cambiarle ni una línea.
// Dónde va: tests/<TuProyecto>.Tests/
// Depende de: xunit, FluentAssertions, Microsoft.Extensions.DependencyInjection y el proyecto Solid (Solid.O.Despues).

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Solid.O.Despues;

namespace Solid.Tests;

public class O_AbiertoCerradoTests
{
    // Tipo NUEVO que no existe en el proyecto Solid: se agrega sin modificar ninguna clase existente.
    private sealed class ComisionEmpresarial : ICalculadorComision
    {
        public string TipoCuenta => "Empresarial";

        public decimal Calcular(Cuenta cuenta) => cuenta.Saldo * 0.001m; // 0.1 % del saldo
    }

    private static ComisionService CrearServicio(params ICalculadorComision[] extras) =>
        new(new ICalculadorComision[] { new ComisionAhorro(), new ComisionCorriente(), new ComisionNomina() }.Concat(extras));

    [Theory]
    [InlineData("Ahorro", 3_000, 100)]
    [InlineData("Ahorro", 8_000, 0)]
    [InlineData("Corriente", 8_000, 250)]
    [InlineData("Nomina", 8_000, 0)]
    public void CalcularComisionMensual_TiposExistentes_DevuelveLaComisionDeCadaTipo(string tipo, decimal saldo, decimal esperado)
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var comision = servicio.CalcularComisionMensual(new Cuenta("001-0001", tipo, saldo));

        // Assert
        comision.Should().Be(esperado);
    }

    [Fact]
    public void CalcularComisionMensual_TipoNuevoSinTocarElServicio_UsaElCalculadorNuevo()
    {
        // Arrange
        var servicio = CrearServicio(new ComisionEmpresarial());

        // Act
        var comision = servicio.CalcularComisionMensual(new Cuenta("EMP-001", "Empresarial", 1_000_000m));

        // Assert
        comision.Should().Be(1_000m);
    }

    [Fact]
    public void CalcularComisionMensual_TipoSinCalculadorRegistrado_LanzaNotSupportedException()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.CalcularComisionMensual(new Cuenta("EMP-001", "Empresarial", 1_000m));

        // Assert
        accion.Should().Throw<NotSupportedException>().WithMessage("*Empresarial*");
    }

    [Fact]
    public void ComisionService_RegistradoEnDI_RecibeTodosLosCalculadoresRegistrados()
    {
        // Arrange: las mismas líneas que irían en Program.cs. El tipo nuevo es solo una línea más.
        var services = new ServiceCollection();
        services.AddScoped<ICalculadorComision, ComisionAhorro>();
        services.AddScoped<ICalculadorComision, ComisionCorriente>();
        services.AddScoped<ICalculadorComision, ComisionNomina>();
        services.AddScoped<ICalculadorComision, ComisionEmpresarial>();
        services.AddScoped<ComisionService>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ComisionService>();

        // Act
        var comision = servicio.CalcularComisionMensual(new Cuenta("EMP-001", "Empresarial", 500_000m));

        // Assert
        comision.Should().Be(500m);
    }
}
