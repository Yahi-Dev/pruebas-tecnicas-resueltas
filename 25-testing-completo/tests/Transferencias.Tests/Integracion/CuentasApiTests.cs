// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de api/cuentas: 201 con Location, 400 con errores por campo, 409 y 404 con ProblemDetails.
// Dónde va: proyecto de tests, Integracion/
// OJO: IClassFixture<ApiFactory> = una sola API para todos los tests de esta clase (arrancarla es lo que cuesta).
//      IAsyncLifetime = InitializeAsync corre antes de CADA test y puede usar await (el constructor no):
//      aquí deja la BD vacía para que ningún test dependa de lo que dejó otro.

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Transferencias.Api.Application;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Integracion;

public class CuentasApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _cliente = factory.CreateClient();

    public Task InitializeAsync() => factory.ReiniciarAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task PostCuenta_DatosValidos_Devuelve201ConLocation()
    {
        // Arrange
        var solicitud = DatosDePrueba.CuentaNueva(numeroCuenta: "2000000001", saldoInicial: 500m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/cuentas", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var creada = await respuesta.Content.ReadFromJsonAsync<CuentaDto>();
        creada.Should().BeEquivalentTo(new { NumeroCuenta = "2000000001", Titular = "Carlos Diaz", Saldo = 500m });
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/cuentas/{creada!.Id}");

        // El Location tiene que llevar a la cuenta recién creada.
        var porLocation = await _cliente.GetFromJsonAsync<CuentaDto>(respuesta.Headers.Location);
        porLocation.Should().BeEquivalentTo(creada);
    }

    [Fact]
    public async Task PostCuenta_DatosInvalidos_Devuelve400ConErroresPorCampo()
    {
        // Arrange
        var solicitud = DatosDePrueba.CuentaNueva(numeroCuenta: "123", email: "no-es-un-correo", saldoInicial: -1m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/cuentas", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problema!.Errors.Keys.Should().BeEquivalentTo("NumeroCuenta", "Email", "SaldoInicial");
        problema.Errors["NumeroCuenta"].Should().ContainSingle()
            .Which.Should().Be("El número de cuenta debe tener 10 dígitos.");
    }

    [Fact]
    public async Task PostCuenta_NumeroRepetido_Devuelve409()
    {
        // Arrange
        await factory.AgregarCuentaAsync(new CuentaBuilder().ConNumero("2000000009").Construir());
        var solicitud = DatosDePrueba.CuentaNueva(numeroCuenta: "2000000009");

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/cuentas", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Detail.Should().Be("Ya existe la cuenta 2000000009.");
    }

    [Fact]
    public async Task GetCuenta_IdQueNoExiste_Devuelve404ConProblemDetails()
    {
        // Arrange
        const int idQueNoExiste = 999;

        // Act
        var respuesta = await _cliente.GetAsync($"api/cuentas/{idQueNoExiste}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema.Should().BeEquivalentTo(new { Status = 404, Title = "No encontrado", Detail = "No existe la cuenta 999." });
    }
}
