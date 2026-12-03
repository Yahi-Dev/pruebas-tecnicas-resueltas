// PARA USAR ESTE ARCHIVO
// Qué hace: HttpMessageHandler falso para probar un cliente HTTP sin red. Devuelve las respuestas en el orden en
//           que se encolan (la última se repite para siempre) y cuenta cuántas llamadas recibió.
// Dónde va: tests/TasasCambio.Tests/Comun/
// Se usa así: services.AddHttpClient(nameof(ITasaCambioClient)).ConfigurePrimaryHttpMessageHandler(() => handler);
// OJO: reemplaza al handler "primario" (el más interno, el que abre sockets). Los reintentos, el circuit breaker
//      y el timeout de Polly quedan por fuera, así que SÍ se prueban de verdad.

using System.Net;
using System.Text;

namespace TasasCambio.Tests.Comun;

public sealed class HandlerFalso : HttpMessageHandler
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _respuestas = new();
    private int _llamadas;

    public int Llamadas => _llamadas;

    public Uri? UltimaUrl { get; private set; }

    public HandlerFalso ResponderJson(string json, HttpStatusCode codigo = HttpStatusCode.OK)
    {
        // Cada llamada recibe un HttpResponseMessage nuevo (el cliente lo descarta con using).
        _respuestas.Enqueue(_ => Task.FromResult(new HttpResponseMessage(codigo)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        }));
        return this;
    }

    public HandlerFalso ResponderError(HttpStatusCode codigo = HttpStatusCode.InternalServerError) =>
        ResponderJson("""{"title":"error simulado"}""", codigo);

    public HandlerFalso Demorar(TimeSpan demora)
    {
        _respuestas.Enqueue(async ct =>
        {
            // OJO: respeta el CancellationToken; así el timeout de Polly puede cortar la espera.
            await Task.Delay(demora, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _llamadas);
        UltimaUrl = request.RequestUri;

        Func<CancellationToken, Task<HttpResponseMessage>> siguiente;
        lock (_respuestas)
        {
            siguiente = _respuestas.Count > 1 ? _respuestas.Dequeue() : _respuestas.Peek();
        }

        return siguiente(cancellationToken);
    }
}
