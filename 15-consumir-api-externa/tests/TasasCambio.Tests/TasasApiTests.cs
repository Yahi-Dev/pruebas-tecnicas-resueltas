// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración: levantan la API completa en memoria (WebApplicationFactory) con el handler del
//           cliente tipado reemplazado por HandlerFalso. Prueban 200, 400, 404, 502 y 503 de punta a punta.
// Dónde va: tests/TasasCambio.Tests/
// Depende de: Program.cs (necesita "public partial class Program { }") y Comun/HandlerFalso.cs.
// OJO: una factory por test, porque la caché y el circuit breaker viven mientras viva la app.

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TasasCambio.Api.ApiExterna;
using TasasCambio.Api.Tasas;
using TasasCambio.Tests.Comun;

namespace TasasCambio.Tests;

public class TasasApiTests
{
    private static WebApplicationFactory<Program> CrearApi(HandlerFalso handler) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // PASO 1: sin espera entre reintentos para que el test sea rápido (pisa appsettings.json).
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["TasasApi:EsperaReintentoMs"] = "0" }));

            // PASO 2: cambiar SOLO el handler primario del cliente tipado. Polly, caché y controllers son los reales.
            builder.ConfigureTestServices(services =>
                services.AddHttpClient(nameof(ITasaCambioClient)).ConfigurePrimaryHttpMessageHandler(() => handler));
        });

    [Fact]
    public async Task GetTasas_ApiExternaResponde_Devuelve200ConLasTasas()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();

        // Act
        var respuesta = await cliente.GetAsync("/api/tasas/USD");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var tasas = await respuesta.Content.ReadFromJsonAsync<TasasDto>();
        tasas!.MonedaBase.Should().Be("USD");
        tasas.Tasas["DOP"].Should().Be(60.5m);
    }

    [Fact]
    public async Task GetConversion_DatosValidos_Devuelve200ConElResultado()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();

        // Act
        var conversion = await cliente.GetFromJsonAsync<ConversionDto>("/api/conversiones?monto=100&de=USD&a=DOP");

        // Assert
        conversion!.Resultado.Should().Be(6050.00m);
    }

    [Fact]
    public async Task GetConversion_MonedaDestinoInexistente_Devuelve404ConProblemDetails()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();

        // Act
        var respuesta = await cliente.GetAsync("/api/conversiones?monto=100&de=USD&a=XYZ");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Title.Should().Be("Moneda no encontrada");
    }

    [Fact]
    public async Task GetConversion_MontoYMonedaInvalidos_Devuelve400SinLlamarALaApiExterna()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderJson(JsonDePrueba.TasasUsd);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();

        // Act
        var respuesta = await cliente.GetAsync("/api/conversiones?monto=-5&de=US&a=DOP");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problema!.Errors.Should().ContainKeys("monto", "de");
        handler.Llamadas.Should().Be(0);
    }

    [Fact]
    public async Task GetTasas_ApiExternaCaida_Devuelve502ConProblemDetails()
    {
        // Arrange
        var handler = new HandlerFalso().ResponderError(HttpStatusCode.InternalServerError);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();

        // Act
        var respuesta = await cliente.GetAsync("/api/tasas/USD");

        // Assert: 1 intento + 3 reintentos (Reintentos = 3 en appsettings.json).
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        handler.Llamadas.Should().Be(4);
    }

    [Fact]
    public async Task GetTasas_ApiExternaSigueFallando_AbreElCircuitoYDevuelve503()
    {
        // Arrange: la primera petición suma 4 fallos; en la segunda, el 5.º fallo abre el circuito.
        var handler = new HandlerFalso().ResponderError(HttpStatusCode.InternalServerError);
        using var api = CrearApi(handler);
        var cliente = api.CreateClient();
        (await cliente.GetAsync("/api/tasas/USD")).StatusCode.Should().Be(HttpStatusCode.BadGateway);

        // Act
        var respuesta = await cliente.GetAsync("/api/tasas/USD");

        // Assert: con el circuito abierto ya no se llama a la API externa.
        respuesta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        respuesta.Headers.RetryAfter.Should().NotBeNull();
        handler.Llamadas.Should().Be(5);
    }
}
