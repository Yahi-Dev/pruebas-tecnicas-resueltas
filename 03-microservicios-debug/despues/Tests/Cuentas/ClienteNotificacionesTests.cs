// Prueba la resiliencia del cliente HTTP con el MISMO registro que usa la API (AgregarClienteNotificaciones),
// cambiando solo el handler final por uno falso.

using System.Diagnostics;
using System.Net;
using Compartido;
using Cuentas.Api.Notificaciones;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tests.Comun;

namespace Tests.Cuentas;

public class ClienteNotificacionesTests : IDisposable
{
    private static readonly NotificacionSolicitud Solicitud = new("1001", "Depósito recibido.");
    private ServiceProvider? _proveedor;

    private ClienteNotificaciones Crear(HandlerFalso handler, Dictionary<string, string?>? ajustes = null)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Servicios:Notificaciones:UrlBase"] = "http://notificaciones.prueba",
            ["Servicios:Notificaciones:Reintentos"] = "2",
            ["Servicios:Notificaciones:EsperaEntreReintentos"] = "00:00:00.010"
        };
        foreach (var (clave, valor) in ajustes ?? new())
            valores[$"Servicios:Notificaciones:{clave}"] = valor;

        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AgregarClienteNotificaciones(configuracion)
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        _proveedor = services.BuildServiceProvider();
        return _proveedor.GetRequiredService<ClienteNotificaciones>();
    }

    [Fact]
    public async Task Reintenta_errores_transitorios_y_termina_bien()
    {
        var handler = HandlerFalso.ConCodigos(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.Accepted);
        var cliente = Crear(handler);

        var enviado = await cliente.EnviarSmsAsync(Solicitud);

        enviado.Should().BeTrue();
        handler.Llamadas.Should().Be(3);
    }

    [Fact]
    public async Task No_reintenta_un_400_porque_no_es_transitorio()
    {
        var handler = HandlerFalso.ConCodigos(HttpStatusCode.BadRequest);
        var cliente = Crear(handler);

        var enviado = await cliente.EnviarSmsAsync(Solicitud);

        enviado.Should().BeFalse();
        handler.Llamadas.Should().Be(1);
    }

    [Fact]
    public async Task Abre_el_circuito_y_deja_de_llamar_al_servicio_caido()
    {
        var handler = HandlerFalso.ConCodigos(HttpStatusCode.ServiceUnavailable);
        var cliente = Crear(handler, new() { ["Reintentos"] = "1", ["CircuitoMinimoLlamadas"] = "2" });

        // 2 intentos fallidos (100 % de fallos con el mínimo de 2 llamadas) -> se abre el circuito.
        (await cliente.EnviarSmsAsync(Solicitud)).Should().BeFalse();
        handler.Llamadas.Should().Be(2);

        // Con el circuito abierto falla al instante, sin llegar al servicio.
        (await cliente.EnviarSmsAsync(Solicitud)).Should().BeFalse();
        handler.Llamadas.Should().Be(2);
    }

    [Fact]
    public async Task Corta_por_timeout_si_el_servicio_no_responde()
    {
        var handler = HandlerFalso.Lento(TimeSpan.FromSeconds(30));
        var cliente = Crear(handler, new() { ["Reintentos"] = "1", ["TimeoutPorIntento"] = "00:00:00.200" });
        var reloj = Stopwatch.StartNew();

        var enviado = await cliente.EnviarSmsAsync(Solicitud);

        enviado.Should().BeFalse();
        handler.Llamadas.Should().Be(2);
        reloj.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5), "sin timeout esperaría los 30 segundos");
    }

    public void Dispose() => _proveedor?.Dispose();
}
