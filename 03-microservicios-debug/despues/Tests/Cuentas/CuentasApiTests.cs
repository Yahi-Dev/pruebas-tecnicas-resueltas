// Pruebas de integración de Cuentas.Api con WebApplicationFactory.
// OJO: los dos servicios tienen una clase Program (top-level statements) y chocarían;
// por eso la fábrica usa otra clase pública del mismo proyecto como marcador (RepositorioCuentas).

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Compartido;
using Cuentas.Api.Controllers;
using Cuentas.Api.Datos;
using Cuentas.Api.Mensajeria;
using Cuentas.Api.Notificaciones;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tests.Comun;

namespace Tests.Cuentas;

public class CuentasApiTests : IDisposable
{
    private readonly PublicadorFalso _publicador = new();
    private WebApplicationFactory<RepositorioCuentas>? _fabrica;

    private HttpClient Crear(HandlerFalso notificaciones)
    {
        _fabrica = new WebApplicationFactory<RepositorioCuentas>().WithWebHostBuilder(b =>
            b.ConfigureTestServices(services =>
            {
                services.AddHttpClient<ClienteNotificaciones>().ConfigurePrimaryHttpMessageHandler(() => notificaciones);
                services.Configure<NotificacionesOptions>(o =>
                {
                    o.Reintentos = 1;
                    o.EsperaEntreReintentos = TimeSpan.FromMilliseconds(10);
                });

                services.RemoveAll<IPublicadorMensajes>();
                services.AddSingleton<IPublicadorMensajes>(_publicador);
            }));

        return _fabrica.CreateClient();
    }

    [Fact]
    public async Task Deposito_propaga_el_correlation_id_a_notificaciones_y_a_la_cola()
    {
        var notificaciones = HandlerFalso.ConCodigos(HttpStatusCode.Accepted);
        var cliente = Crear(notificaciones);
        var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/cuentas/1001/depositos")
        {
            Content = JsonContent.Create(new { monto = 250 })
        };
        peticion.Headers.Add(CorrelationIdMiddleware.Encabezado, "prueba-123");

        var respuesta = await cliente.SendAsync(peticion);

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Headers.GetValues(CorrelationIdMiddleware.Encabezado).Should().ContainSingle().Which.Should().Be("prueba-123");
        notificaciones.CorrelationIds.Should().ContainSingle().Which.Should().Be("prueba-123");
        _publicador.Publicados.Should().ContainSingle().Which.CorrelationId.Should().Be("prueba-123");
    }

    [Fact]
    public async Task Sin_encabezado_genera_un_correlation_id_nuevo()
    {
        var cliente = Crear(HandlerFalso.ConCodigos(HttpStatusCode.Accepted));

        var respuesta = await cliente.GetAsync("/api/cuentas/1001");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Headers.GetValues(CorrelationIdMiddleware.Encabezado).Single().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Si_notificaciones_esta_caido_el_deposito_se_hace_igual_y_lo_informa()
    {
        var notificaciones = HandlerFalso.ConCodigos(HttpStatusCode.ServiceUnavailable);
        var cliente = Crear(notificaciones);

        var respuesta = await cliente.PostAsJsonAsync("/api/cuentas/1001/depositos", new { monto = 100 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<DepositoRespuesta>();
        cuerpo!.Saldo.Should().Be(5100m);
        cuerpo.SmsEnviado.Should().BeFalse();
        cuerpo.CorreoEncolado.Should().BeTrue();
        notificaciones.Llamadas.Should().Be(2, "1 intento + 1 reintento");
    }

    [Fact]
    public async Task Monto_invalido_devuelve_400_con_el_correlation_id_en_el_cuerpo()
    {
        var cliente = Crear(HandlerFalso.ConCodigos(HttpStatusCode.Accepted));

        var respuesta = await cliente.PostAsJsonAsync("/api/cuentas/1001/depositos", new { monto = 0 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("correlationId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Cuenta_inexistente_devuelve_404()
    {
        var cliente = Crear(HandlerFalso.ConCodigos(HttpStatusCode.Accepted));

        var respuesta = await cliente.PostAsJsonAsync("/api/cuentas/9999/depositos", new { monto = 100 });

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_responde_200()
    {
        var cliente = Crear(HandlerFalso.ConCodigos(HttpStatusCode.Accepted));

        var respuesta = await cliente.GetAsync("/health");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    public void Dispose() => _fabrica?.Dispose();
}
