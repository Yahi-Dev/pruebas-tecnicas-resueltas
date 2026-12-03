// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración con la API completa: el endpoint encola el trabajo en Hangfire, el servidor de Hangfire
//           lo corre en segundo plano y el test espera a ver el resultado en la bitácora y en los préstamos.
// Dónde va: tests/Procesos.Tests/

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Procesos.Api.Controllers;
using Procesos.Api.Datos;
using Procesos.Api.Procesos;

namespace Procesos.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // VA CONECTADO CON: Program.cs, que devuelve los enums como texto ("Vencido") con JsonStringEnumConverter.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly HttpClient _cliente = factory.CreateClient();

    private async Task<List<T>> GetAsync<T>(string url) => (await _cliente.GetFromJsonAsync<List<T>>(url, Json))!;

    [Fact]
    public async Task PrestamosVencidos_SeEncolaEnHangfire_ElServidorLoCorreYCambiaLosEstados()
    {
        (await GetAsync<PrestamoDto>("/api/prestamos")).Should().OnlyContain(p => p.Estado != EstadoPrestamo.Vencido);

        var respuesta = await _cliente.PostAsync("/api/procesos/prestamos-vencidos", null);

        respuesta.StatusCode.Should().Be(HttpStatusCode.Accepted);
        // El POST no espera al trabajo. La bitácora se escribe al final del trabajo: cuando aparece, ya terminó.
        var limite = DateTime.UtcNow.AddSeconds(15);
        List<EjecucionProceso> ejecuciones;
        while ((ejecuciones = await GetAsync<EjecucionProceso>("/api/procesos/ejecuciones")).Count == 0 && DateTime.UtcNow < limite)
            await Task.Delay(100);

        ejecuciones.Should().ContainSingle().Which.Should().Match<EjecucionProceso>(e =>
            e.Proceso == PrestamosVencidosJob.NombreProceso && e.Exitosa && e.Procesados == 2);
        (await GetAsync<PrestamoDto>("/api/prestamos")).Select(p => (p.Numero, p.Estado, p.DiasAtraso)).Should().Equal(
            ("P-0001", EstadoPrestamo.Vencido, 1),
            ("P-0002", EstadoPrestamo.Vigente, 0),
            ("P-0003", EstadoPrestamo.Pagado, 0),
            ("P-0004", EstadoPrestamo.Vencido, 45));
    }

    [Fact]
    public async Task Intereses_DosVecesElMismoDia_LaSegundaNoAplicaNada()
    {
        var primera = await _cliente.PostAsync("/api/procesos/intereses", null);
        var segunda = await _cliente.PostAsync("/api/procesos/intereses", null);

        (await primera.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cuentas").GetInt32().Should().Be(2);
        (await segunda.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("cuentas").GetInt32().Should().Be(0);
        (await GetAsync<CuentaAhorro>("/api/cuentas")).Single(c => c.Numero == "2000000001").Saldo.Should().Be(100_006.85m);
    }

    [Fact]
    public async Task Dashboard_PeticionQueNoVieneDeLocalhost_DevuelveNoAutorizado()
    {
        // En el TestServer la petición no trae IP, y el filtro por defecto de Hangfire solo deja pasar a localhost.
        var respuesta = await _cliente.GetAsync("/hangfire");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
