// PARA USAR ESTE ARCHIVO
// Qué hace: tests de GET api/v1/cuentas y GET api/v1/cuentas/{id}: paginación, filtros, contrato JSON y 404.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory. Datos semilla: 12 cuentas (6 Ahorro, 6 Corriente), la 4 y la 10 inactivas.
// OJO: esta clase solo lee; los tests que crean o borran están en CrudTests (cada clase tiene su propia base).

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cuentas.Api.Application.Comun;
using Cuentas.Api.Application.Cuentas;
using Cuentas.Api.Domain;
using FluentAssertions;

namespace Cuentas.Api.Tests;

public class ListadoTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    private Task<PaginaResultado<CuentaDto>?> ListarAsync(string query = "") =>
        _cliente.GetFromJsonAsync<PaginaResultado<CuentaDto>>($"api/v1/cuentas{query}", ApiFactory.Json);

    [Fact]
    public async Task GetCuentas_SinParametros_DevuelveLaPrimeraPaginaDe10()
    {
        var pagina = await ListarAsync();

        pagina!.Items.Should().HaveCount(10);
        pagina.Items.Select(c => c.Id).Should().BeInAscendingOrder();
        pagina.Pagina.Should().Be(1);
        pagina.TamanoPagina.Should().Be(10);
        pagina.TotalRegistros.Should().Be(12);
        pagina.TotalPaginas.Should().Be(2);
    }

    [Fact]
    public async Task GetCuentas_SegundaPagina_DevuelveLasQueFaltan()
    {
        var pagina = await ListarAsync("?pagina=2&tamanoPagina=10");

        pagina!.Items.Select(c => c.NumeroCuenta).Should().Equal("1000000011", "1000000012");
    }

    [Fact]
    public async Task GetCuentas_TamanoMayorQueElMaximo_UsaElMaximoDeLaConfiguracion()
    {
        var pagina = await ListarAsync("?tamanoPagina=500");

        pagina!.TamanoPagina.Should().Be(50);
        pagina.Items.Should().HaveCount(12);
    }

    [Fact]
    public async Task GetCuentas_FiltroPorTipoYActiva_DevuelveSoloLasQueCumplenAmbos()
    {
        var pagina = await ListarAsync("?tipo=Corriente&activa=false");

        pagina!.Items.Select(c => c.NumeroCuenta).Should().Equal("1000000004", "1000000010");
        pagina.TotalRegistros.Should().Be(2);
    }

    [Fact]
    public async Task GetCuentas_FiltroPorTitular_BuscaPorParteDelNombreSinDistinguirMayusculas()
    {
        var pagina = await ListarAsync("?titular=MART");

        pagina!.Items.Should().ContainSingle().Which.Titular.Should().Be("José Martínez");
    }

    [Fact]
    public async Task GetCuentas_PaginaCero_Devuelve400ConElCampoQueFalla()
    {
        var respuesta = await _cliente.GetAsync("api/v1/cuentas?pagina=0");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("errors").EnumerateObject().Select(e => e.Name).Should().ContainSingle(n => n.Equals("pagina", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetCuentas_Json_TieneLosNombresQueUsaElFront()
    {
        // Contrato con el proyecto 30 (React): si este test falla, el front deja de mostrar datos.
        var json = await _cliente.GetFromJsonAsync<JsonElement>("api/v1/cuentas?tamanoPagina=1");

        json.EnumerateObject().Select(p => p.Name).Should().Equal("items", "pagina", "tamanoPagina", "totalRegistros", "totalPaginas");
        var cuenta = json.GetProperty("items")[0];
        cuenta.EnumerateObject().Select(p => p.Name).Should().Equal("id", "numeroCuenta", "titular", "tipo", "saldo", "activa", "fechaCreacion");
        cuenta.GetProperty("tipo").GetString().Should().Be("Ahorro");
        cuenta.GetProperty("fechaCreacion").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task GetCuenta_IdExistente_DevuelveLaCuenta()
    {
        var cuenta = await _cliente.GetFromJsonAsync<CuentaDto>("api/v1/cuentas/2", ApiFactory.Json);

        cuenta!.NumeroCuenta.Should().Be("1000000002");
        cuenta.Tipo.Should().Be(TipoCuenta.Corriente);
        cuenta.Saldo.Should().Be(8_500.50m);
    }

    [Fact]
    public async Task GetCuenta_IdInexistente_Devuelve404ConCodigoYTraceId()
    {
        var respuesta = await _cliente.GetAsync("api/v1/cuentas/999");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("codigo").GetString().Should().Be("cuenta.no_encontrada");
        problema.GetProperty("detail").GetString().Should().Be("No existe una cuenta con id 999.");
        problema.TryGetProperty("traceId", out _).Should().BeTrue();
    }
}
