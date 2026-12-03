// PARA USAR ESTE ARCHIVO
// Qué hace: tests de lo que rodea a los endpoints: health checks, CORS, versionado, 404 de rutas, rate limiting (429),
//           error no controlado (500 sin stack trace) y Options inválidas que no dejan arrancar la API.
// Dónde va: proyecto de tests.
// Depende de: ApiFactory y ApiConAjustes.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Cuentas.Api.Application.Comun;
using Cuentas.Api.Application.Cuentas;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cuentas.Api.Tests;

public class InfraestructuraTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = factory.CreateClient();

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/ready")]
    public async Task HealthChecks_ConLaBaseArriba_DevuelvenHealthy(string ruta)
    {
        var json = await _cliente.GetFromJsonAsync<JsonElement>(ruta);

        json.GetProperty("estado").GetString().Should().Be("Healthy");
    }

    [Fact]
    public async Task HealthReady_IncluyeElCheckDeLaBase()
    {
        var json = await _cliente.GetFromJsonAsync<JsonElement>("/health/ready");

        json.GetProperty("checks")[0].GetProperty("nombre").GetString().Should().Be("base-de-datos");
    }

    [Theory]
    [InlineData("http://localhost:5173")]   // Vite (React)
    [InlineData("http://localhost:4200")]   // Angular
    public async Task Cors_OrigenPermitido_DevuelveLaCabeceraAllowOrigin(string origen)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "api/v1/cuentas");
        peticion.Headers.Add("Origin", origen);

        var respuesta = await _cliente.SendAsync(peticion);

        respuesta.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(origen);
    }

    [Fact]
    public async Task Cors_OrigenNoPermitido_NoDevuelveLaCabecera()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "api/v1/cuentas");
        peticion.Headers.Add("Origin", "http://otro-sitio.example");

        var respuesta = await _cliente.SendAsync(peticion);

        respuesta.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task Versionado_LaRespuestaInformaLasVersionesSoportadas()
    {
        var respuesta = await _cliente.GetAsync("api/v1/cuentas");

        respuesta.Headers.GetValues("api-supported-versions").Should().Equal("1.0");
    }

    [Fact]
    public async Task RutaQueNoExiste_Devuelve404ComoProblemDetails()
    {
        var respuesta = await _cliente.GetAsync("api/v1/no-existe");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task RateLimiting_PasarseDelLimite_Devuelve429ConRetryAfterYLosHealthChecksSiguenRespondiendo()
    {
        // Arrange: 3 peticiones por minuto en vez de 100 cada 10 segundos.
        await using var api = new ApiConAjustes(new() { ["RateLimit:PermisosPorVentana"] = "3", ["RateLimit:VentanaSegundos"] = "60" });
        var cliente = api.CreateClient();

        // Act
        var codigos = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            codigos.Add((await cliente.GetAsync("api/v1/cuentas")).StatusCode);
        var rechazada = await cliente.GetAsync("api/v1/cuentas/1");

        // Assert
        codigos.Should().Equal(HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
        rechazada.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rechazada.Headers.RetryAfter.Should().NotBeNull();
        rechazada.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        (await cliente.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ErrorNoControlado_Devuelve500ConTraceIdYSinElDetalleDeLaExcepcion()
    {
        await using var api = new ApiConServicioQueFalla();
        var cliente = api.CreateClient();

        var respuesta = await cliente.GetAsync("api/v1/cuentas");

        respuesta.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        cuerpo.Should().Contain("traceId").And.NotContain("Server=").And.NotContain("at Cuentas.Api");
    }

    [Theory]
    [InlineData("Paginacion:TamanoPorDefecto", "0", "*TamanoPorDefecto*")]
    [InlineData("Paginacion:TamanoPorDefecto", "80", "*TamanoPorDefecto no puede ser mayor que TamanoMaximo*")]
    [InlineData("RateLimit:VentanaSegundos", "-5", "*VentanaSegundos*")]
    public void OpcionesInvalidas_LaApiNoArrancaYElErrorDiceQueValorEstaMal(string clave, string valor, string mensaje)
    {
        using var api = new ApiConAjustes(new() { [clave] = valor });

        var arrancar = () => api.CreateClient();

        arrancar.Should().Throw<OptionsValidationException>().WithMessage(mensaje);
    }

    // La API con un ICuentaService que siempre lanza excepción (el último registro gana).
    private sealed class ApiConServicioQueFalla : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(s => s.AddScoped<ICuentaService, ServicioQueFalla>());
        }
    }

    // Simula un fallo de infraestructura (por ejemplo, la base se cayó a mitad de la consulta).
    private sealed class ServicioQueFalla : ICuentaService
    {
        private static Exception Fallo() =>
            new InvalidOperationException("Server=10.0.0.5;Password=no-debe-salir: conexión perdida");

        public Task<PaginaResultado<CuentaDto>> ListarAsync(CuentaFiltro filtro, CancellationToken ct = default) => throw Fallo();
        public Task<Result<CuentaDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default) => throw Fallo();
        public Task<Result<CuentaDto>> CrearAsync(CrearCuentaDto dto, CancellationToken ct = default) => throw Fallo();
        public Task<Result> ActualizarAsync(int id, ActualizarCuentaDto dto, CancellationToken ct = default) => throw Fallo();
        public Task<Result> EliminarAsync(int id, CancellationToken ct = default) => throw Fallo();
    }
}
