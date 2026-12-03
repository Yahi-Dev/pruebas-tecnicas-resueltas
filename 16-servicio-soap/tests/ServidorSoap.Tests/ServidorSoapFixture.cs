// PARA USAR ESTE ARCHIVO
// Qué hace: levanta el servidor SOAP DE VERDAD (Kestrel + CoreWCF) en un puerto libre una vez por clase de tests
//           y lo apaga al terminar.
// Dónde va: tests/ServidorSoap.Tests/
// Depende de: ServidorSoap/Program.cs (Program.CrearApp y Program.RutaServicio).
// Se usa así: public class MisTests : IClassFixture<ServidorSoapFixture>

using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;

namespace ServidorSoap.Tests;

public sealed class ServidorSoapFixture : IAsyncLifetime
{
    private WebApplication? _app;

    public string UrlBase { get; private set; } = "";

    public string UrlServicio => UrlBase + Program.RutaServicio;

    public async Task InitializeAsync()
    {
        // PASO 1: pedir un puerto libre al sistema operativo (así no choca con el 5160 si el servidor está corriendo).
        UrlBase = $"http://127.0.0.1:{BuscarPuertoLibre()}";

        // PASO 2: misma configuración que Program.Main, cambiando solo la URL y el ambiente.
        _app = Program.CrearApp(["--urls", UrlBase, "--environment", "Testing"]);
        await _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_app is null)
            return;

        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private static int BuscarPuertoLibre()
    {
        var oyente = new TcpListener(IPAddress.Loopback, 0);
        oyente.Start();
        var puerto = ((IPEndPoint)oyente.LocalEndpoint).Port;
        oyente.Stop();
        return puerto;
    }
}
