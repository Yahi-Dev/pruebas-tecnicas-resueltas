// PARA USAR ESTE ARCHIVO
// Qué hace: tests de integración de api/transferencias: la petición pasa por routing, validación, controller,
//           servicio, EF Core (SQLite en memoria) y ManejadorErrores, igual que en producción. Solo el reloj,
//           el correo y la lista de sanciones son fakes (los puso ApiFactory con ConfigureTestServices).
// Dónde va: proyecto de tests, Integracion/
// OJO: InitializeAsync (IAsyncLifetime) corre antes de CADA test: deja la BD vacía y crea las dos cuentas.

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Transferencias.Api.Application;
using Transferencias.Api.Domain;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Integracion;

public class TransferenciasApiTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _cliente = factory.CreateClient();
    private Cuenta _origen = null!;
    private Cuenta _destino = null!;

    public async Task InitializeAsync()
    {
        await factory.ReiniciarAsync();
        _origen = await factory.AgregarCuentaAsync(
            new CuentaBuilder().ConTitular("Ana Perez").ConEmail("ana.perez@correo.com").ConSaldo(20_000m).Construir());
        _destino = await factory.AgregarCuentaAsync(
            new CuentaBuilder().ConTitular("Maria Gomez").ConEmail("maria.gomez@correo.com").ConSaldo(0m).Construir());
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<decimal> SaldoDeAsync(int cuentaId) =>
        (await _cliente.GetFromJsonAsync<CuentaDto>($"api/cuentas/{cuentaId}"))!.Saldo;

    [Fact]
    public async Task PostTransferencia_DatosValidos_Devuelve201ConLocationYMueveLosSaldos()
    {
        // Arrange
        var solicitud = DatosDePrueba.Transferencia(_origen.Id, _destino.Id, 1_500m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        var creada = await respuesta.Content.ReadFromJsonAsync<TransferenciaDto>();
        creada!.FechaUtc.Should().Be(ApiFactory.HoraInicial.UtcDateTime);   // la hora del reloj falso
        respuesta.Headers.Location!.AbsolutePath.Should().Be($"/api/transferencias/{creada.Id}");
        (await _cliente.GetFromJsonAsync<TransferenciaDto>(respuesta.Headers.Location)).Should().BeEquivalentTo(creada);

        (await SaldoDeAsync(_origen.Id)).Should().Be(18_500m);
        (await SaldoDeAsync(_destino.Id)).Should().Be(1_500m);
        factory.Notificador.Enviadas.Should().ContainSingle()
            .Which.Para.Should().Be("ana.perez@correo.com");
    }

    [Fact]
    public async Task PostTransferencia_SaldoInsuficiente_Devuelve422ConProblemDetails()
    {
        // Arrange
        var solicitud = DatosDePrueba.Transferencia(_origen.Id, _destino.Id, 20_000.01m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Detail.Should().Be("Saldo insuficiente: disponible 20,000.00, solicitado 20,000.01.");
        problema.Extensions["codigo"]!.ToString().Should().Be("SALDO_INSUFICIENTE");
        factory.Notificador.Enviadas.Should().BeEmpty();
    }

    [Fact]
    public async Task PostTransferencia_MontoConTresDecimales_Devuelve400ConCodigo()
    {
        // Arrange: pasa el [Range] del DTO, pero el servicio no acepta más de 2 decimales.
        var solicitud = DatosDePrueba.Transferencia(_origen.Id, _destino.Id, 10.505m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Extensions["codigo"]!.ToString().Should().Be("MONTO_INVALIDO");
    }

    [Fact]
    public async Task PostTransferencia_DestinoEnListaDeSanciones_Devuelve422YNoMueveDinero()
    {
        // Arrange: el fake de la lista de sanciones responde true para este titular.
        factory.ListaSanciones.NombresEnLista.Add("Maria Gomez");
        var solicitud = DatosDePrueba.Transferencia(_origen.Id, _destino.Id, 10_000m);

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("api/transferencias", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Extensions["codigo"]!.ToString().Should().Be("DESTINO_EN_REVISION");
        factory.ListaSanciones.Consultas.Should().Be(1);
        (await SaldoDeAsync(_origen.Id)).Should().Be(20_000m);
    }

    [Fact]
    public async Task PostTransferencia_ListaDeSancionesCaida_Devuelve503()
    {
        // Arrange: WithWebHostBuilder crea una copia de la API solo para este test, con un reemplazo más.
        //          Sirve cuando un test necesita otra configuración; los demás siguen con la factory compartida.
        await using var apiConListaCaida = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IListaSancionesClient>();
                services.AddSingleton<IListaSancionesClient>(new ListaSancionesFalsa { SimularCaida = true });
            }));
        var cliente = apiConListaCaida.CreateClient();
        var solicitud = DatosDePrueba.Transferencia(_origen.Id, _destino.Id, 15_000m);

        // Act
        var respuesta = await cliente.PostAsJsonAsync("api/transferencias", solicitud);

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Title.Should().Be("Servicio externo no disponible");
        problema.Extensions["codigo"]!.ToString().Should().Be("LISTA_SANCIONES_NO_DISPONIBLE");
        (await SaldoDeAsync(_origen.Id)).Should().Be(20_000m);
    }

    [Fact]
    public async Task GetTransferencia_IdQueNoExiste_Devuelve404()
    {
        // Arrange
        const int idQueNoExiste = 999;

        // Act
        var respuesta = await _cliente.GetAsync($"api/transferencias/{idQueNoExiste}");

        // Assert
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        problema!.Detail.Should().Be("No existe la transferencia 999.");
    }
}
