// Pruebas de integración de Notificaciones.Api (con el consumidor en memoria corriendo de verdad).

using System.Net;
using System.Net.Http.Json;
using Compartido;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Notificaciones.Api.Mensajeria;

namespace Tests.Notificaciones;

public class NotificacionesApiTests : IDisposable
{
    private WebApplicationFactory<RegistroNotificaciones>? _fabrica;

    private HttpClient Crear(int porcentajeFallos = 0)
    {
        _fabrica = new WebApplicationFactory<RegistroNotificaciones>().WithWebHostBuilder(b =>
            b.UseSetting("Simulacion:PorcentajeFallos", porcentajeFallos.ToString()));
        return _fabrica.CreateClient();
    }

    [Fact]
    public async Task Mensaje_repetido_en_la_cola_genera_un_solo_correo()
    {
        var cliente = Crear();
        var repetido = new MovimientoRealizado(Guid.NewGuid(), "1001", "Deposito", 100m, 5100m, DateTime.UtcNow, "prueba-1");
        var testigo = new MovimientoRealizado(Guid.NewGuid(), "1002", "Deposito", 50m, 1550m, DateTime.UtcNow, "prueba-2");

        await cliente.PostAsJsonAsync("/api/cola/mensajes", repetido);
        await cliente.PostAsJsonAsync("/api/cola/mensajes", repetido);
        await cliente.PostAsJsonAsync("/api/cola/mensajes", testigo);

        // La cola es FIFO: cuando aparece el correo del testigo, los dos anteriores ya se procesaron.
        var enviadas = await EsperarAsync(cliente, lista => lista.Any(n => n.Contains("Correo a 1002")));

        enviadas.Count(n => n.Contains("Correo a 1001")).Should().Be(1);
    }

    [Fact]
    public async Task Sms_responde_503_cuando_se_simula_la_caida()
    {
        var cliente = Crear(porcentajeFallos: 100);

        var respuesta = await cliente.PostAsJsonAsync("/api/notificaciones", new NotificacionSolicitud("1001", "Hola"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Devuelve_el_mismo_correlation_id_que_recibe()
    {
        var cliente = Crear();
        var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/notificaciones/enviadas");
        peticion.Headers.Add(CorrelationIdMiddleware.Encabezado, "prueba-789");

        var respuesta = await cliente.SendAsync(peticion);

        respuesta.Headers.GetValues(CorrelationIdMiddleware.Encabezado).Single().Should().Be("prueba-789");
    }

    [Fact]
    public async Task Health_responde_200()
    {
        var respuesta = await Crear().GetAsync("/health");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<string[]> EsperarAsync(HttpClient cliente, Func<string[], bool> condicion)
    {
        for (var intento = 0; intento < 50; intento++)
        {
            var lista = await cliente.GetFromJsonAsync<string[]>("/api/notificaciones/enviadas") ?? [];
            if (condicion(lista))
                return lista;
            await Task.Delay(100);
        }

        throw new TimeoutException("El consumidor no procesó los mensajes a tiempo.");
    }

    public void Dispose() => _fabrica?.Dispose();
}
