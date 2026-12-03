// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de los errores 1, 4, 5, 6 y 7 (auditoría con await, N+1, inyección SQL, null y códigos HTTP).
// Dónde va: CuentasApi.Tests/
// Depende de: CuentasApiFactory, ContadorDeConsultas y los DTOs de la API.
// Registrar: no hace falta, xUnit los encuentra solo. Se corren con dotnet test.

using System.Net;
using System.Net.Http.Json;
using CuentasApi.Dtos;
using FluentAssertions;

namespace CuentasApi.Tests;

public class CuentasControllerTests : IClassFixture<CuentasApiFactory>
{
    private readonly CuentasApiFactory _factory;
    private readonly HttpClient _client;

    public CuentasControllerTests(CuentasApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // Error 4: N+1.
    [Fact]
    public async Task Listar_ConVariasCuentas_HaceUnaSolaConsulta()
    {
        // Arrange
        _factory.Contador.Reiniciar();

        // Act
        var cuentas = await _client.GetFromJsonAsync<List<CuentaResumenDto>>("/api/cuentas");

        // Assert
        cuentas.Should().NotBeNull();
        cuentas!.Count.Should().BeGreaterThanOrEqualTo(4);
        cuentas.Single(c => c.Id == 1).Titular.Should().Be("Ana Martínez");
        cuentas.Single(c => c.Id == 1).UltimasTransacciones.Should().HaveCount(3);
        _factory.Contador.Total.Should().Be(1, "con Select al DTO EF arma un solo SELECT, sin una consulta por cuenta");
    }

    // Error 5: inyección SQL.
    [Fact]
    public async Task Buscar_ConInyeccionSql_NoDevuelveCuentas()
    {
        // Arrange
        var ataque = Uri.EscapeDataString("x' OR 1=1 --");

        // Act
        var cuentas = await _client.GetFromJsonAsync<List<CuentaDetalleDto>>($"/api/cuentas/buscar?titular={ataque}");

        // Assert
        cuentas.Should().BeEmpty("el texto va como parámetro, no como parte del SQL");
    }

    [Fact]
    public async Task Buscar_PorNombre_DevuelveSoloLasCuentasDelTitular()
    {
        // Act
        var cuentas = await _client.GetFromJsonAsync<List<CuentaDetalleDto>>("/api/cuentas/buscar?titular=Ana");

        // Assert
        cuentas.Should().HaveCount(2).And.OnlyContain(c => c.Titular == "Ana Martínez");
    }

    // Error 6: null sin validar.
    [Fact]
    public async Task ObtenerPorId_CuentaNoExiste_Devuelve404()
    {
        // Act
        var respuesta = await _client.GetAsync("/api/cuentas/9999");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ObtenerPorId_CuentaExiste_DevuelveTitular()
    {
        // Act
        var cuenta = await _client.GetFromJsonAsync<CuentaDetalleDto>("/api/cuentas/1");

        // Assert
        cuenta!.Numero.Should().Be("1001-0001");
        cuenta.Titular.Should().Be("Ana Martínez");
    }

    // Error 7: códigos HTTP.
    [Theory]
    [InlineData("depositar")]
    [InlineData("retirar")]
    public async Task Movimiento_MontoCero_Devuelve400(string operacion)
    {
        // Act
        var respuesta = await _client.PostAsJsonAsync($"/api/cuentas/1/{operacion}", new MovimientoDto(0m));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("depositar")]
    [InlineData("retirar")]
    public async Task Movimiento_CuentaNoExiste_Devuelve404(string operacion)
    {
        // Act
        var respuesta = await _client.PostAsJsonAsync($"/api/cuentas/9999/{operacion}", new MovimientoDto(10m));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Retirar_SaldoInsuficiente_Devuelve409YNoTocaElSaldo()
    {
        // Arrange
        var cuentaId = await _factory.CrearCuentaAsync(50m);

        // Act
        var respuesta = await _client.PostAsJsonAsync($"/api/cuentas/{cuentaId}/retirar", new MovimientoDto(80m));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await _factory.LeerSaldoAsync(cuentaId)).Should().Be(50m);
    }

    // Error 1: la auditoría se guarda con await, antes de responder.
    [Fact]
    public async Task Depositar_MontoValido_GuardaMovimientoYAuditoriaAntesDeResponder()
    {
        // Arrange
        var cuentaId = await _factory.CrearCuentaAsync(100m);

        // Act
        var respuesta = await _client.PostAsJsonAsync($"/api/cuentas/{cuentaId}/depositar", new MovimientoDto(25m));

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultado = await respuesta.Content.ReadFromJsonAsync<MovimientoResultadoDto>();
        resultado!.Saldo.Should().Be(125m);
        (await _factory.ContarAsync(db => db.Transacciones.Where(t => t.CuentaId == cuentaId))).Should().Be(1);
        (await _factory.ContarAsync(db => db.Auditorias.Where(a => a.Accion.EndsWith($"en la cuenta {cuentaId}"))))
            .Should().Be(1);
    }
}
