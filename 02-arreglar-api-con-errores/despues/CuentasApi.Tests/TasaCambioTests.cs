// PARA USAR ESTE ARCHIVO
// Qué hace: tests de los errores 3, 8, 10 y 11 (cliente HTTP tipado y async, sin catch vacío, opciones validadas al arrancar).
// Dónde va: CuentasApi.Tests/
// Depende de: CuentasApiFactory (ConConfiguracion cambia una clave de appsettings solo para un test).
// Registrar: no hace falta, xUnit los encuentra solo.

using System.Net;
using System.Net.Http.Json;
using CuentasApi.Dtos;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace CuentasApi.Tests;

public class TasaCambioTests : IClassFixture<CuentasApiFactory>
{
    private readonly CuentasApiFactory _factory;

    public TasaCambioTests(CuentasApiFactory factory)
    {
        _factory = factory;
    }

    // Errores 3 y 11: cliente tipado + async de punta a punta.
    [Fact]
    public async Task SaldoEnDolares_CuentaExiste_UsaLaTasaDelServicio()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var resultado = await client.GetFromJsonAsync<SaldoUsdDto>("/api/cuentas/1/saldo-usd");

        // Assert
        resultado!.TasaUsd.Should().Be(60.50m);
        resultado.SaldoUsd.Should().Be(Math.Round(15000m / 60.50m, 2));
    }

    // Error 8: si el servicio de tasas falla, 503 (no un 200 con saldo 0 escondido por un catch vacío).
    [Fact]
    public async Task SaldoEnDolares_ServicioDeTasasCaido_Devuelve503()
    {
        // Arrange: la URL existe pero la ruta no, el servicio responde 404.
        using var factory = _factory.ConConfiguracion("TasaCambio:UrlBase", "http://localhost/ruta-que-no-existe/");
        var client = factory.CreateClient();

        // Act
        var respuesta = await client.GetAsync("/api/cuentas/1/saldo-usd");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    // Error 10: configuración validada al arrancar.
    [Fact]
    public void Arrancar_SinUrlBase_FallaAlArrancarConMensajeClaro()
    {
        // Arrange
        using var factory = _factory.ConConfiguracion("TasaCambio:UrlBase", "");

        // Act
        var arrancar = () => factory.CreateClient();

        // Assert
        arrancar.Should().Throw<OptionsValidationException>().WithMessage("*UrlBase*");
    }
}
