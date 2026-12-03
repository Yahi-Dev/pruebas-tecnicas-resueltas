using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Patrones.Adapter;

namespace Patrones.Tests;

public class AdapterTests
{
    private static BuroCreditoAdapter Adapter(ServicioBuroLegado buro) => new(buro, NullLogger<BuroCreditoAdapter>.Instance);

    [Fact]
    public async Task ConsultarAsync_CedulaConHistorial_TraduceLaRespuestaDelBuroViejo()
    {
        // Act: el buró viejo responde "00|40212345678|0615|C|380000.50|02".
        var reporte = await Adapter(new ServicioBuroLegado()).ConsultarAsync("402-1234567-8");

        // Assert
        reporte.Should().Be(new ReporteCredito("402-1234567-8", 615, NivelRiesgo.Medio, 380_000.50m, 2));
    }

    [Fact]
    public async Task ConsultarAsync_SinHistorial_DevuelveNull()
    {
        // Act
        var reporte = await Adapter(new ServicioBuroLegado()).ConsultarAsync("001-7654321-3");

        // Assert
        reporte.Should().BeNull();
    }

    [Fact]
    public async Task ConsultarAsync_CedulaConGuiones_LlamaAlBuroConLosOnceDigitos()
    {
        // Arrange
        var buro = new Mock<ServicioBuroLegado>();
        buro.Setup(b => b.ConsultarHistorial(It.IsAny<string>())).Returns("01|00112345673");

        // Act
        await Adapter(buro.Object).ConsultarAsync(" 001-1234567-3 ");

        // Assert
        buro.Verify(b => b.ConsultarHistorial("00112345673"), Times.Once);
    }

    [Fact]
    public async Task ConsultarAsync_BuroResponde99_LanzaBuroNoDisponible()
    {
        // Arrange
        var buro = new Mock<ServicioBuroLegado>();
        buro.Setup(b => b.ConsultarHistorial(It.IsAny<string>())).Returns("99|40212345678");

        // Act
        var consultar = () => Adapter(buro.Object).ConsultarAsync("402-1234567-8");

        // Assert
        await consultar.Should().ThrowAsync<BuroNoDisponibleException>()
            .WithMessage("El buró de crédito no está disponible. Intenta de nuevo en unos minutos.");
    }

    [Fact]
    public async Task ConsultarAsync_RespuestaIncompleta_LanzaFormatException()
    {
        // Arrange
        var buro = new Mock<ServicioBuroLegado>();
        buro.Setup(b => b.ConsultarHistorial(It.IsAny<string>())).Returns("00|40212345678|0615");

        // Act
        var consultar = () => Adapter(buro.Object).ConsultarAsync("402-1234567-8");

        // Assert
        await consultar.Should().ThrowAsync<FormatException>()
            .WithMessage("El buró respondió algo que no se entiende: '00|40212345678|0615'.");
    }

    [Fact]
    public async Task ConsultarAsync_CedulaConLetras_NoLlamaAlBuro()
    {
        // Arrange
        var buro = new Mock<ServicioBuroLegado>();

        // Act
        var consultar = () => Adapter(buro.Object).ConsultarAsync("402-ABC4567-8");

        // Assert
        await consultar.Should().ThrowAsync<ArgumentException>().WithMessage("La cédula '402-ABC4567-8' no tiene 11 dígitos.*");
        buro.Verify(b => b.ConsultarHistorial(It.IsAny<string>()), Times.Never);
    }
}
