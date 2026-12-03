// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el cliente HTTP de la lista de sanciones sin red: el HttpClient recibe un HttpMessageHandler
//           falso (Ayudas/ManejadorHttpFalso.cs) que devuelve la respuesta que el test quiere.
// Dónde va: proyecto de tests, Unitarios/
// CAMBIA AQUÍ: la URL base es inventada (sanciones.test); nunca sale a la red.

using System.Net;
using FluentAssertions;
using Transferencias.Api.Infrastructure;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Unitarios;

public class ListaSancionesHttpClientTests
{
    private static ListaSancionesHttpClient CrearCliente(ManejadorHttpFalso manejador) =>
        new(new HttpClient(manejador) { BaseAddress = new Uri("http://sanciones.test/") });

    [Theory]
    [InlineData("""{"nombre":"Maria Gomez","enLista":true}""", true)]
    [InlineData("""{"nombre":"Maria Gomez","enLista":false}""", false)]
    public async Task EstaEnListaAsync_RespuestaDelServicio_DevuelveElValorDeEnLista(string json, bool esperado)
    {
        // Arrange
        var cliente = CrearCliente(new ManejadorHttpFalso(HttpStatusCode.OK, json));

        // Act
        var resultado = await cliente.EstaEnListaAsync("Maria Gomez");

        // Assert
        resultado.Should().Be(esperado);
    }

    [Fact]
    public async Task EstaEnListaAsync_NombreConEspacios_PideLaUrlConElNombreCodificado()
    {
        // Arrange
        var manejador = new ManejadorHttpFalso(HttpStatusCode.OK, """{"nombre":"Maria Gomez","enLista":false}""");
        var cliente = CrearCliente(manejador);

        // Act
        await cliente.EstaEnListaAsync("Maria Gomez");

        // Assert
        manejador.UltimaPeticion!.Method.Should().Be(HttpMethod.Get);
        manejador.UltimaPeticion.RequestUri!.AbsoluteUri.Should().Be("http://sanciones.test/api/sanciones?nombre=Maria%20Gomez");
    }

    [Fact]
    public async Task EstaEnListaAsync_ServicioResponde500_LanzaHttpRequestException()
    {
        // Arrange
        var cliente = CrearCliente(new ManejadorHttpFalso(HttpStatusCode.InternalServerError, """{"error":"falla interna"}"""));

        // Act
        var accion = () => cliente.EstaEnListaAsync("Maria Gomez");

        // Assert
        await accion.Should().ThrowAsync<HttpRequestException>()
            .WithMessage("Response status code does not indicate success: 500 (Internal Server Error).");
    }
}
