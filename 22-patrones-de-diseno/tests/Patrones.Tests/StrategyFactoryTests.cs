using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Patrones.Dominio;
using Patrones.Factory;
using Patrones.Servicios;
using Patrones.Strategy;

namespace Patrones.Tests;

public class StrategyFactoryTests : BaseDePrueba
{
    private readonly ComisionFactory _factory = new();

    public static TheoryData<TipoCuenta, decimal, decimal> Casos => new()
    {
        { TipoCuenta.Ahorro, 4_999.99m, 150m },
        { TipoCuenta.Ahorro, 5_000m, 0m },
        { TipoCuenta.Corriente, 49_999.99m, 350m },
        { TipoCuenta.Corriente, 50_000m, 0m },
        { TipoCuenta.Nomina, 0m, 0m },
    };

    [Theory]
    [MemberData(nameof(Casos))]
    public void CalcularComision_SegunTipoYSaldo_CobraLoQueDiceSuEstrategia(TipoCuenta tipo, decimal saldo, decimal esperada)
    {
        // Arrange
        var cuenta = new Cuenta { Tipo = tipo, Saldo = saldo };

        // Act
        var comision = _factory.CalcularComision(cuenta);

        // Assert
        comision.Should().Be(esperada);
    }

    [Theory]
    [InlineData(TipoCuenta.Ahorro, typeof(ComisionAhorro))]
    [InlineData(TipoCuenta.Corriente, typeof(ComisionCorriente))]
    [InlineData(TipoCuenta.Nomina, typeof(ComisionNomina))]
    public void Crear_CadaTipoDeCuenta_DevuelveSuEstrategia(TipoCuenta tipo, Type esperada)
    {
        // Act
        var estrategia = _factory.Crear(tipo);

        // Assert
        estrategia.Should().BeOfType(esperada);
    }

    [Fact]
    public void Crear_TipoSinRegla_LanzaNotSupportedConElTipo()
    {
        // Act
        var crear = () => _factory.Crear((TipoCuenta)99);

        // Assert
        crear.Should().Throw<NotSupportedException>().WithMessage("No hay regla de comisión para las cuentas de tipo 99.");
    }

    [Fact]
    public async Task CobrarComisionesDelMes_CuentasSembradas_CobraSegunElTipoYSoloALasActivas()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ComisionService>();

        // Act
        var cobradas = await servicio.CobrarComisionesDelMesAsync();

        // Assert
        cobradas.Should().Equal(
            new ComisionCobrada("1000000001", TipoCuenta.Ahorro, 150m, 3_350m),
            new ComisionCobrada("1000000002", TipoCuenta.Corriente, 350m, 31_650m));
        CuentaGuardada("1000000001").Saldo.Should().Be(3_350m);
        CuentaGuardada("1000000005").Saldo.Should().Be(2_000m, "la cuenta inactiva no se revisa, aunque esté bajo el mínimo");
    }

    [Fact]
    public async Task CobrarComisionesDelMes_SaldoMenorQueLaComision_CobraSoloLoQueHay()
    {
        // Arrange: Ana queda con 100 y su comisión es 150.
        using (var preparar = NuevoScope())
        {
            var ana = await preparar.ServiceProvider.GetRequiredService<Repositorio.IUnitOfWork>().Cuentas.ObtenerPorNumeroAsync("1000000001");
            ana!.Saldo = 100m;
            await preparar.ServiceProvider.GetRequiredService<Repositorio.IUnitOfWork>().GuardarCambiosAsync();
        }

        using var scope = NuevoScope();

        // Act
        var cobradas = await scope.ServiceProvider.GetRequiredService<ComisionService>().CobrarComisionesDelMesAsync();

        // Assert
        cobradas[0].Should().Be(new ComisionCobrada("1000000001", TipoCuenta.Ahorro, 100m, 0m));
        CuentaGuardada("1000000001").Saldo.Should().Be(0m);
    }
}
