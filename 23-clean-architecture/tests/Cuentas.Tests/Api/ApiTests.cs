// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de punta a punta: HTTP -> controller -> caso de uso -> dominio -> EF Core -> SQLite,
//           y de vuelta las excepciones convertidas en 400, 404 y 422.
// OJO: todos los tests de esta clase comparten la base (IClassFixture). Ninguno depende del orden: los que cambian
//      saldos trabajan sobre una cuenta que crean ellos mismos.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace Cuentas.Tests.Api;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage respuesta) =>
        (await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync())).RootElement;

    private async Task<int> AbrirCuentaAsync(decimal deposito)
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", tipo = "Corriente", depositoInicial = deposito });
        respuesta.EnsureSuccessStatusCode();
        return (await JsonAsync(respuesta)).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task Post_DatosValidos_Devuelve201ConLocation()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", tipo = "Corriente", depositoInicial = 1500 });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var cuenta = await JsonAsync(respuesta);
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/cuentas/{cuenta.GetProperty("id").GetInt32()}");
        cuenta.GetProperty("tipo").GetString().Should().Be("Corriente");
        cuenta.GetProperty("saldo").GetDecimal().Should().Be(1500m);
    }

    [Fact]
    public async Task Post_FormatoInvalido_Devuelve400ConUnErrorPorCampo()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "", tipo = "Ahorro", depositoInicial = 10.555 });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("title").GetString().Should().Be("Los datos enviados no son válidos.");
        problema.GetProperty("errors").EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("Titular", "DepositoInicial");
        problema.GetProperty("errors").GetProperty("Titular")[0].GetString().Should().Be("'Titular' no debería estar vacío.");
    }

    [Fact]
    public async Task Post_SinTitular_Devuelve400DelValidadorEnEspanol()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { tipo = "Ahorro", depositoInicial = 1000 });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("title").GetString().Should().Be("Los datos enviados no son válidos.");
        problema.GetProperty("errors").GetProperty("Titular")[0].GetString().Should().Be("'Titular' no debería estar vacío.");
    }

    [Fact]
    public async Task Post_DepositoBajoElMinimo_Devuelve422ConLaReglaDelDominio()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", tipo = "Ahorro", depositoInicial = 100 });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(respuesta)).GetProperty("detail").GetString().Should().Be("Una cuenta Ahorro se abre con al menos 500.00.");
    }

    [Fact]
    public async Task Retiro_MayorQueElSaldo_Devuelve422ConElMotivo()
    {
        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas/3/retiros", new { monto = 900_000 });

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(respuesta)).GetProperty("detail").GetString().Should().StartWith("Saldo insuficiente en la cuenta 1000000003.");
    }

    [Fact]
    public async Task Get_CuentaQueNoExiste_Devuelve404ConTraceId()
    {
        // Act
        var respuesta = await _cliente.GetAsync("/api/cuentas/999");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("detail").GetString().Should().Be("No existe la cuenta con id 999.");
        problema.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Deposito_EnUnaCuentaNueva_ApareceEnElDetalleComoUltimoMovimiento()
    {
        // Arrange
        var id = await AbrirCuentaAsync(1_000m);

        // Act
        var deposito = await _cliente.PostAsJsonAsync($"/api/cuentas/{id}/depositos", new { monto = 250.50, descripcion = "Depósito en ventanilla" });
        var detalle = await JsonAsync(await _cliente.GetAsync($"/api/cuentas/{id}"));

        // Assert
        deposito.StatusCode.Should().Be(HttpStatusCode.OK);
        detalle.GetProperty("saldo").GetDecimal().Should().Be(1_250.50m);
        var movimientos = detalle.GetProperty("ultimosMovimientos");
        movimientos.GetArrayLength().Should().Be(2);
        movimientos[0].GetProperty("descripcion").GetString().Should().Be("Depósito en ventanilla");
        movimientos[0].GetProperty("saldoDespues").GetDecimal().Should().Be(1_250.50m);
    }

    [Fact]
    public async Task Listar_FiltroPorTitular_DevuelveSoloLasQueCoinciden()
    {
        // Act
        var pagina = await JsonAsync(await _cliente.GetAsync("/api/cuentas?titular=rodr"));

        // Assert
        pagina.GetProperty("total").GetInt32().Should().Be(1);
        pagina.GetProperty("elementos")[0].GetProperty("titular").GetString().Should().Be("Luis Rodríguez");
    }
}
