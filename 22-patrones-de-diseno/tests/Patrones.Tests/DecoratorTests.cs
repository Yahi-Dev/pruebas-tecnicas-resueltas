using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Patrones.Adapter;
using Patrones.Decorator;
using Patrones.Repositorio;

namespace Patrones.Tests;

public class DecoratorTests : BaseDePrueba
{
    private static readonly ReporteCredito ReporteDeLuis = new("402-1234567-8", 615, NivelRiesgo.Medio, 380_000.50m, 2);

    [Fact]
    public async Task ObtenerPorNumeroAsync_ConElDecoratorDeLog_DevuelveLaCuentaYAnotaElTiempo()
    {
        // Arrange: DI entrega el decorator, con el repositorio de EF Core adentro.
        using var scope = NuevoScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<ICuentaRepository>();

        // Act
        var cuenta = await repositorio.ObtenerPorNumeroAsync("1000000003");

        // Assert
        repositorio.Should().BeOfType<CuentaRepositoryConLog>();
        cuenta!.Titular.Should().Be("Carmen Peña");
        Logs.Mensajes.Should().Contain(m => m.StartsWith("Information: Repositorio de cuentas: ObtenerPorNumero(1000000003) en "));
    }

    [Fact]
    public async Task ConsultarAsync_MismaCedulaConYSinGuiones_ElBuroSeConsultaUnaSolaVez()
    {
        // Arrange
        var interno = new Mock<IBuroCredito>();
        interno.Setup(b => b.ConsultarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(ReporteDeLuis);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var buro = new BuroCreditoConCache(interno.Object, cache);

        // Act
        var primera = await buro.ConsultarAsync("402-1234567-8");
        var segunda = await buro.ConsultarAsync("40212345678");

        // Assert
        segunda.Should().Be(primera);
        interno.Verify(b => b.ConsultarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarAsync_SinHistorial_NoSeGuardaYSeVuelveAPreguntar()
    {
        // Arrange
        var interno = new Mock<IBuroCredito>();
        interno.Setup(b => b.ConsultarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((ReporteCredito?)null);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var buro = new BuroCreditoConCache(interno.Object, cache);

        // Act
        await buro.ConsultarAsync("001-7654321-3");
        await buro.ConsultarAsync("001-7654321-3");

        // Assert
        interno.Verify(b => b.ConsultarAsync("001-7654321-3", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ResolverIBuroCredito_DesdeDI_EsLaCacheConElAdapterAdentro()
    {
        // Arrange
        using var scope = NuevoScope();
        var buro = scope.ServiceProvider.GetRequiredService<IBuroCredito>();

        // Act
        var reporte = await buro.ConsultarAsync("001-1234567-3");

        // Assert
        buro.Should().BeOfType<BuroCreditoConCache>();
        reporte.Should().Be(new ReporteCredito("001-1234567-3", 702, NivelRiesgo.Bajo, 45_000m, 0));
        Logs.Mensajes.Should().ContainSingle(m => m.Contains("Consultando el buró de crédito para la cédula 001-1234567-3"));
    }
}
