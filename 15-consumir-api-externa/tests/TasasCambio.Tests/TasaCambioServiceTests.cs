// PARA USAR ESTE ARCHIVO
// Qué hace: tests del servicio: la caché evita la segunda llamada a la API externa y la conversión redondea bien.
// Dónde va: tests/TasasCambio.Tests/
// Depende de: Comun/HandlerFalso.cs y Comun/ServiciosDePrueba.cs.

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TasasCambio.Api.ApiExterna;
using TasasCambio.Api.Tasas;
using TasasCambio.Tests.Comun;

namespace TasasCambio.Tests;

public class TasaCambioServiceTests
{
    [Fact]
    public async Task ObtenerTasas_DosConsultasSeguidas_LlamaALaApiExternaUnaSolaVez()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var servicio = servicios.GetRequiredService<ITasaCambioService>();

        // Act
        var primera = await servicio.ObtenerTasasAsync("USD");
        var segunda = await servicio.ObtenerTasasAsync("usd");

        // Assert
        handler.Llamadas.Should().Be(1);
        segunda.Should().BeSameAs(primera);
    }

    [Fact]
    public async Task ObtenerTasas_PrimeraLlamadaFalla_NoGuardaElErrorEnCache()
    {
        // Arrange: la primera vez falla en todos los intentos (1 + 1 reintento) y luego responde bien.
        var handler = new HandlerFalso()
            .ResponderError(HttpStatusCode.InternalServerError)
            .ResponderError(HttpStatusCode.InternalServerError)
            .ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler, reintentos: 1);
        var servicio = servicios.GetRequiredService<ITasaCambioService>();
        await FluentActions.Awaiting(() => servicio.ObtenerTasasAsync("USD")).Should().ThrowAsync<ApiExternaException>();

        // Act
        var tasas = await servicio.ObtenerTasasAsync("USD");

        // Assert
        tasas.Should().NotBeNull();
        handler.Llamadas.Should().Be(3);
    }

    [Theory]
    [InlineData(100, 6050.00)]
    [InlineData(0.01, 0.61)]    // 0.605 -> 0.61 (AwayFromZero)
    [InlineData(33.33, 2016.47)] // 2016.465 -> 2016.47
    public async Task Convertir_MontoValido_MultiplicaPorLaTasaYRedondeaADosDecimales(decimal monto, decimal esperado)
    {
        // Arrange (USD -> DOP = 60.5)
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var servicio = servicios.GetRequiredService<ITasaCambioService>();

        // Act
        var conversion = await servicio.ConvertirAsync(monto, "USD", "dop");

        // Assert
        conversion!.Resultado.Should().Be(esperado);
        conversion.A.Should().Be("DOP");
        conversion.Tasa.Should().Be(60.5m);
    }

    [Fact]
    public async Task Convertir_MonedaDestinoInexistente_DevuelveNull()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var servicio = servicios.GetRequiredService<ITasaCambioService>();

        // Act
        var conversion = await servicio.ConvertirAsync(100, "USD", "XYZ");

        // Assert
        conversion.Should().BeNull();
    }
}
