// PARA USAR ESTE ARCHIVO
// Qué hace: tests del error 9 (condición de carrera): muchos retiros o depósitos al mismo tiempo sobre la misma cuenta.
// Dónde va: CuentasApi.Tests/
// Depende de: CuentasApiFactory (SQLite en memoria con Cache=Shared, una conexión por DbContext).
// Registrar: no hace falta, xUnit los encuentra solo.

using System.Net;
using System.Net.Http.Json;
using CuentasApi.Dtos;
using FluentAssertions;

namespace CuentasApi.Tests;

public class ConcurrenciaTests : IClassFixture<CuentasApiFactory>
{
    private readonly CuentasApiFactory _factory;
    private readonly HttpClient _client;

    public ConcurrenciaTests(CuentasApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Retirar_DiezRetirosALaVez_NoDejaSaldoNegativo()
    {
        // Arrange: saldo 100 y 10 retiros de 30 al mismo tiempo; solo caben 3.
        var cuentaId = await _factory.CrearCuentaAsync(100m);

        // Act
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            _client.PostAsJsonAsync($"/api/cuentas/{cuentaId}/retirar", new MovimientoDto(30m))));

        // Assert
        respuestas.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(3);
        respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(7);
        (await _factory.LeerSaldoAsync(cuentaId)).Should().Be(10m);
        (await _factory.ContarAsync(db => db.Transacciones.Where(t => t.CuentaId == cuentaId))).Should().Be(3);
    }

    [Fact]
    public async Task Depositar_DiezDepositosALaVez_NoSePierdeNinguno()
    {
        // Arrange
        var cuentaId = await _factory.CrearCuentaAsync(0m);

        // Act
        var respuestas = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            _client.PostAsJsonAsync($"/api/cuentas/{cuentaId}/depositar", new MovimientoDto(10m))));

        // Assert
        respuestas.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        (await _factory.LeerSaldoAsync(cuentaId)).Should().Be(100m);
    }
}
