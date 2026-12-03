// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de los endpoints (HTTP de verdad contra la API en memoria) y sus códigos de respuesta.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory. OJO: la base se comparte entre los tests de esta clase, por eso no se asumen saldos fijos.

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Transferencias.Api.Application.Cuentas;
using Transferencias.Api.Application.Transferencias;

namespace Transferencias.Tests;

public class TransferenciasApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente;

    public TransferenciasApiTests(ApiFactory factory) => _cliente = factory.CreateClient();

    [Fact]
    public async Task GetCuentas_SinFiltros_DevuelveLasCuentasSemilla()
    {
        // Act
        var cuentas = await _cliente.GetFromJsonAsync<List<CuentaDto>>("api/cuentas");

        // Assert
        cuentas.Should().HaveCount(3);
    }

    [Fact]
    public async Task PostTransferencia_DatosValidos_Devuelve200ConComprobanteYActualizaSaldos()
    {
        // Arrange
        var antes = await _cliente.GetFromJsonAsync<CuentaDetalleDto>("api/cuentas/1");

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias",
            new CrearTransferenciaDto(1, 2, 250m, "Prueba de integración"));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var comprobante = await respuesta.Content.ReadFromJsonAsync<ComprobanteDto>();
        comprobante!.Monto.Should().Be(250m);
        comprobante.Referencia.Should().NotBeEmpty();

        var despues = await _cliente.GetFromJsonAsync<CuentaDetalleDto>("api/cuentas/1");
        despues!.Saldo.Should().Be(antes!.Saldo - 250m);
        despues.UltimosMovimientos.Should().Contain(m => m.Referencia == comprobante.Referencia && m.Tipo == "Debito");
    }

    [Theory]
    [InlineData(1, 2, -50, HttpStatusCode.BadRequest)]                 // monto negativo
    [InlineData(1, 1, 100, HttpStatusCode.BadRequest)]                 // misma cuenta
    [InlineData(999, 2, 100, HttpStatusCode.NotFound)]                 // cuenta inexistente
    [InlineData(1, 2, 1_000_000, HttpStatusCode.UnprocessableEntity)]  // saldo insuficiente
    public async Task PostTransferencia_CasoDeError_DevuelveCodigoEsperado(
        int origenId, int destinoId, int monto, HttpStatusCode esperado)
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias",
            new CrearTransferenciaDto(origenId, destinoId, monto, null));

        // Assert
        respuesta.StatusCode.Should().Be(esperado);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }
}
