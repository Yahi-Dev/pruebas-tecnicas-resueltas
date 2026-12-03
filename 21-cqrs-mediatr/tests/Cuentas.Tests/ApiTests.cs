// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración con la API completa: controller -> MediatR -> behaviors -> handler -> base, y las
//           excepciones convertidas en ProblemDetails (400, 404 y 422).
// Dónde va: tests/Cuentas.Tests/

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace Cuentas.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Post_CuentaValida_Devuelve201ConLocationYLaCuenta()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", tipo = "Ahorro", depositoInicial = 1500 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var cuenta = await JsonAsync(respuesta);
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/cuentas/{cuenta.GetProperty("id").GetInt32()}");
        cuenta.GetProperty("tipo").GetString().Should().Be("Ahorro");
        cuenta.GetProperty("saldo").GetDecimal().Should().Be(1500m);
    }

    [Fact]
    public async Task Post_DatosInvalidos_Devuelve400ConUnErrorPorCampo()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "", tipo = "Corriente", depositoInicial = 10.555 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("title").GetString().Should().Be("Los datos enviados no son válidos.");
        problema.GetProperty("errors").EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("Titular", "DepositoInicial");
        problema.GetProperty("errors").GetProperty("Titular")[0].GetString().Should().Be("'Titular' no debería estar vacío.");
    }

    [Fact]
    public async Task Post_SinTitular_Devuelve400DelValidadorEnEspanol()
    {
        // Sin SuppressImplicit... en Program.cs, esto respondería "The Titular field is required." sin pasar por MediatR.
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { tipo = "Ahorro", depositoInicial = 1000 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("title").GetString().Should().Be("Los datos enviados no son válidos.");
        problema.GetProperty("errors").GetProperty("Titular")[0].GetString().Should().Be("'Titular' no debería estar vacío.");
    }

    [Fact]
    public async Task Post_TipoNumericoQueNoExiste_Devuelve400PorElTipo()
    {
        // JsonStringEnumConverter acepta números: el 5 llega como un TipoCuenta que no existe y lo para IsInEnum.
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas", new { titular = "Pedro Almonte", tipo = 5, depositoInicial = 0 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JsonAsync(respuesta)).GetProperty("errors").TryGetProperty("Tipo", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Retiro_MayorQueElSaldo_Devuelve422ConElMotivo()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/cuentas/3/retiros", new { monto = 5000 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(respuesta)).GetProperty("detail").GetString().Should().StartWith("Saldo insuficiente en la cuenta 1000000003.");
    }

    [Fact]
    public async Task Get_CuentaQueNoExiste_Devuelve404ConProblemDetails()
    {
        var respuesta = await _cliente.GetAsync("/api/cuentas/999");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problema = await JsonAsync(respuesta);
        problema.GetProperty("detail").GetString().Should().Be("No existe la cuenta 999.");
        problema.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Deposito_LuegoDetalle_ElMovimientoSaleDePrimero()
    {
        var deposito = await _cliente.PostAsJsonAsync("/api/cuentas/2/depositos", new { monto = 250.75, descripcion = "Depósito en ventanilla" });
        var detalle = await _cliente.GetFromJsonAsync<JsonElement>("/api/cuentas/2");

        deposito.StatusCode.Should().Be(HttpStatusCode.OK);
        var primero = detalle.GetProperty("ultimosMovimientos")[0];
        primero.GetProperty("descripcion").GetString().Should().Be("Depósito en ventanilla");
        primero.GetProperty("monto").GetDecimal().Should().Be(250.75m);
    }

    [Fact]
    public async Task Listar_FiltroPorTitular_DevuelveSoloLasQueCoinciden()
    {
        var pagina = await _cliente.GetFromJsonAsync<JsonElement>("/api/cuentas?titular=ana&pagina=1&tamanoPagina=10");

        pagina.GetProperty("total").GetInt32().Should().Be(2);
        pagina.GetProperty("elementos").EnumerateArray().Select(c => c.GetProperty("titular").GetString())
            .Should().Equal("Ana Martínez", "Ana Peña");
    }

    [Fact]
    public async Task Listar_TamanoDePaginaFueraDeRango_Devuelve400()
    {
        var respuesta = await _cliente.GetAsync("/api/cuentas?tamanoPagina=500");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
