using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Patrones.Datos;
using Patrones.Dominio;
using Patrones.Repositorio;
using Patrones.Specification;

namespace Patrones.Tests;

public class SpecificationTests : BaseDePrueba
{
    private async Task<string[]> NumerosEnLaBase(Specification<Cuenta> especificacion)
    {
        using var scope = NuevoScope();
        var cuentas = await scope.ServiceProvider.GetRequiredService<ICuentaRepository>().ListarAsync(especificacion);
        return cuentas.Select(c => c.Numero).ToArray();
    }

    [Fact]
    public async Task ListarAsync_AhorroActivaConSaldoBajoElMinimo_DevuelveSoloAna()
    {
        // Arrange: Rosa también tiene ahorro bajo el mínimo, pero está inactiva.
        var regla = new CuentaActivaSpec().And(new TipoCuentaSpec(TipoCuenta.Ahorro)).And(new SaldoMenorQueSpec(5_000m));

        // Act
        var numeros = await NumerosEnLaBase(regla);

        // Assert
        numeros.Should().Equal("1000000001");
    }

    [Fact]
    public async Task ListarAsync_ActivasSinMovimientosEnUnAnio_DevuelveSoloJose()
    {
        // Arrange
        var regla = new CuentaActivaSpec().And(new SinMovimientosDesdeSpec(Hoy.UtcDateTime.AddYears(-1)));

        // Act
        var numeros = await NumerosEnLaBase(regla);

        // Assert
        numeros.Should().Equal("1000000004");
    }

    [Fact]
    public async Task ListarAsync_CorrienteONomina_DevuelveLuisYJose()
    {
        // Arrange
        var regla = new TipoCuentaSpec(TipoCuenta.Corriente).Or(new TipoCuentaSpec(TipoCuenta.Nomina));

        // Act
        var numeros = await NumerosEnLaBase(regla);

        // Assert
        numeros.Should().Equal("1000000002", "1000000004");
    }

    [Fact]
    public async Task ListarAsync_NoActivas_DevuelveSoloRosa()
    {
        // Act
        var numeros = await NumerosEnLaBase(new CuentaActivaSpec().Not());

        // Assert
        numeros.Should().Equal("1000000005");
    }

    [Fact]
    public async Task EsSatisfechaPor_EnMemoria_DaLoMismoQueLaConsultaEnLaBase()
    {
        // Arrange
        var regla = new CuentaActivaSpec().And(new SaldoMenorQueSpec(5_000m).Or(new TipoCuentaSpec(TipoCuenta.Corriente)));
        using var scope = NuevoScope();
        var todas = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Cuentas.ToListAsync();

        // Act
        var enMemoria = todas.Where(regla.EsSatisfechaPor).Select(c => c.Numero).ToArray();
        var enLaBase = await NumerosEnLaBase(regla);

        // Assert
        enMemoria.Should().Equal(enLaBase).And.Equal("1000000001", "1000000002", "1000000004");
    }
}
