// PARA USAR ESTE ARCHIVO
// Qué hace: tests del cliente tipado con el handler falso: parseo del JSON, reintentos, timeout, JSON inválido
//           y moneda inexistente. Polly corre de verdad (solo se cambia el handler que abre sockets).
// Dónde va: tests/TasasCambio.Tests/
// Depende de: Comun/HandlerFalso.cs, Comun/ServiciosDePrueba.cs y Comun/JsonDePrueba.cs.

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using TasasCambio.Api.ApiExterna;
using TasasCambio.Tests.Comun;

namespace TasasCambio.Tests;

public class TasaCambioClientTests
{
    [Fact]
    public async Task ObtenerTasas_RespuestaValida_DeserializaTasasFechaYUrl()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var tasas = await cliente.ObtenerTasasAsync("usd");

        // Assert
        tasas.Should().NotBeNull();
        tasas!.MonedaBase.Should().Be("USD");
        tasas.Tasas["DOP"].Should().Be(60.5m);
        tasas.ActualizadoUtc.Should().Be(new DateTime(2026, 12, 3, 0, 2, 31, DateTimeKind.Utc));
        handler.UltimaUrl.Should().Be(new Uri("http://localhost:5151/v6/latest/USD"));
    }

    [Fact]
    public async Task ObtenerTasas_DosFallosYLuegoExito_ReintentaYDevuelveTasas()
    {
        // Arrange: 500, 503 y a la tercera responde bien.
        var handler = new HandlerFalso()
            .ResponderError(HttpStatusCode.InternalServerError)
            .ResponderError(HttpStatusCode.ServiceUnavailable)
            .ResponderJson(JsonDePrueba.TasasUsd);
        using var servicios = ServiciosDePrueba.Crear(handler, reintentos: 3);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var tasas = await cliente.ObtenerTasasAsync("USD");

        // Assert
        tasas!.Tasas.Should().ContainKey("DOP");
        handler.Llamadas.Should().Be(3);
    }

    [Fact]
    public async Task ObtenerTasas_ApiNoRespondeATiempo_LanzaErrorControlado504()
    {
        // Arrange: la API tarda 30 s; cada intento se corta a 1 s y hay 1 reintento (2 intentos en total).
        var handler = new HandlerFalso().Demorar(TimeSpan.FromSeconds(30));
        using var servicios = ServiciosDePrueba.Crear(handler, reintentos: 1, timeoutPorIntentoSegundos: 1);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var accion = () => cliente.ObtenerTasasAsync("USD");

        // Assert
        var error = await accion.Should().ThrowAsync<ApiExternaException>();
        error.Which.StatusCode.Should().Be(504);
        handler.Llamadas.Should().Be(2);
    }

    [Fact]
    public async Task ObtenerTasas_JsonInvalido_LanzaErrorControlado502SinReintentar()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.Invalido);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var accion = () => cliente.ObtenerTasasAsync("USD");

        // Assert: un 200 con cuerpo roto no es transitorio, reintentar no lo arregla.
        var error = await accion.Should().ThrowAsync<ApiExternaException>();
        error.Which.StatusCode.Should().Be(502);
        error.Which.InnerException.Should().BeAssignableTo<System.Text.Json.JsonException>();
        handler.Llamadas.Should().Be(1);
    }

    [Fact]
    public async Task ObtenerTasas_ApiSigueFallando_LanzaErrorControlado502TrasLosReintentos()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderError(HttpStatusCode.InternalServerError);
        using var servicios = ServiciosDePrueba.Crear(handler, reintentos: 2);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var accion = () => cliente.ObtenerTasasAsync("USD");

        // Assert: 1 intento + 2 reintentos.
        (await accion.Should().ThrowAsync<ApiExternaException>()).Which.StatusCode.Should().Be(502);
        handler.Llamadas.Should().Be(3);
    }

    [Fact]
    public async Task ObtenerTasas_MonedaNoSoportada_DevuelveNull()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.MonedaNoSoportada);
        using var servicios = ServiciosDePrueba.Crear(handler);
        var cliente = servicios.GetRequiredService<ITasaCambioClient>();

        // Act
        var tasas = await cliente.ObtenerTasasAsync("XYZ");

        // Assert
        tasas.Should().BeNull();
    }
}
