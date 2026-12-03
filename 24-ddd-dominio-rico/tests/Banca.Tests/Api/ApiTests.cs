// PARA USAR ESTE ARCHIVO
// Qué hace: tests de punta a punta: HTTP -> caso de uso -> dominio -> EF Core -> SQLite, y las reglas rotas
//           convertidas en 422 con su "codigo".
// OJO: los tests comparten la base (IClassFixture). Los que mueven dinero abren cuentas propias; los que usan las
//      cuentas de ejemplo solo prueban operaciones que fallan, así ninguno depende del orden.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banca.Domain.Cuentas;
using FluentAssertions;

namespace Banca.Tests.Api;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage respuesta) =>
        (await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync())).RootElement;

    private async Task<string> AbrirConSaldoAsync(decimal saldo)
    {
        var abierta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", moneda = "DOP" });
        abierta.EnsureSuccessStatusCode();
        var numero = (await JsonAsync(abierta)).GetProperty("numero").GetString()!;

        var deposito = await _cliente.PostAsJsonAsync($"/api/cuentas/{numero}/depositos", new { monto = saldo, moneda = "DOP" });
        deposito.EnsureSuccessStatusCode();
        return numero;
    }

    [Fact]
    public async Task Post_Abrir_Devuelve201ConLocationPorNumero()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", moneda = "USD" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var cuenta = await JsonAsync(respuesta);
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/cuentas/{cuenta.GetProperty("numero").GetString()}");
        cuenta.GetProperty("saldo").GetDecimal().Should().Be(0m);
        cuenta.GetProperty("moneda").GetString().Should().Be("USD");
    }

    [Fact]
    public async Task Transferencia_ConFondos_Devuelve200ConLosDosSaldosYPublicaElEvento()
    {
        // Arrange
        var origen = await AbrirConSaldoAsync(10_000m);
        var destino = await AbrirConSaldoAsync(500m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/transferencias", new { origen, destino, monto = 2_500.75m, moneda = "DOP" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultado = await JsonAsync(respuesta);
        resultado.GetProperty("origen").GetProperty("saldo").GetDecimal().Should().Be(7_499.25m);
        resultado.GetProperty("destino").GetProperty("saldo").GetDecimal().Should().Be(3_000.75m);
        factory.Captura.Recibidos.OfType<TransferenciaRealizada>()
            .Should().ContainSingle(e => e.Origen == origen && e.Destino == destino);
    }

    [Fact]
    public async Task Transferencia_SinFondos_Devuelve422ConElCodigoYElMotivo()
    {
        // Arrange
        var origen = await AbrirConSaldoAsync(100m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/transferencias", new { origen, destino = "1000000001", monto = 5_000, moneda = "DOP" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("codigo").GetString().Should().Be("saldo-insuficiente");
        problema.GetProperty("detail").GetString().Should()
            .Be($"Saldo insuficiente en la cuenta {origen}. Disponible: DOP 100.00, solicitado: DOP 5,000.00.");
    }

    [Fact]
    public async Task Transferencia_ACuentaEnDolares_Devuelve422MonedaDistinta()
    {
        // Act: 1000000004 es la cuenta en dólares de los datos de ejemplo
        var respuesta = await _cliente.PostAsJsonAsync("/api/transferencias", new { origen = "1000000001", destino = "1000000004", monto = 1_000, moneda = "DOP" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(respuesta)).GetProperty("codigo").GetString().Should().Be("moneda-distinta");
    }

    [Fact]
    public async Task Retiro_CuentaBloqueada_Devuelve422ConTraceId()
    {
        // Act: 1000000005 viene bloqueada en los datos de ejemplo
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas/1000000005/retiros", new { monto = 100, moneda = "DOP" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("codigo").GetString().Should().Be("cuenta-bloqueada");
        problema.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Deposito_MontoConTresDecimales_Devuelve422()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas/1000000002/depositos", new { monto = 10.555m, moneda = "DOP" });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(respuesta)).GetProperty("detail").GetString().Should().Be("El monto 10.555 tiene más de 2 decimales.");
    }

    [Fact]
    public async Task Get_CuentaQueNoExiste_Devuelve404()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/api/cuentas/9999999999");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await JsonAsync(respuesta)).GetProperty("detail").GetString().Should().Be("No existe la cuenta 9999999999.");
    }

    [Fact]
    public async Task Retiro_ConFondos_ApareceEnElDetalleComoUltimoMovimiento()
    {
        // Arrange
        var numero = await AbrirConSaldoAsync(1_000m);

        // Act
        var retiro = await _cliente.PostAsJsonAsync($"/api/cuentas/{numero}/retiros", new { monto = 300, moneda = "DOP", concepto = "Retiro en cajero" });
        var detalle = await JsonAsync(await _cliente.GetAsync($"/api/cuentas/{numero}"));

        // Assert
        retiro.StatusCode.Should().Be(HttpStatusCode.OK);
        detalle.GetProperty("saldo").GetDecimal().Should().Be(700m);
        var ultimo = detalle.GetProperty("ultimosMovimientos")[0];
        ultimo.GetProperty("tipo").GetString().Should().Be("Retiro");
        ultimo.GetProperty("concepto").GetString().Should().Be("Retiro en cajero");
        ultimo.GetProperty("saldoDespues").GetDecimal().Should().Be(700m);
    }
}
