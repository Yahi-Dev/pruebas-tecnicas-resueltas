// Dobles de prueba: un HttpMessageHandler que responde lo que le digamos (para simular a Notificaciones)
// y un publicador que guarda los mensajes en memoria (para no depender de la cola).

using System.Collections.Concurrent;
using System.Net;
using Compartido;
using Cuentas.Api.Mensajeria;

namespace Tests.Comun;

public class HandlerFalso : HttpMessageHandler
{
    private readonly Func<int, CancellationToken, Task<HttpResponseMessage>> _responder;
    private int _llamadas;

    public HandlerFalso(Func<int, CancellationToken, Task<HttpResponseMessage>> responder)
    {
        _responder = responder;
    }

    public int Llamadas => _llamadas;

    public ConcurrentQueue<string?> CorrelationIds { get; } = new();

    // Responde los códigos en orden; el último se repite para siempre.
    public static HandlerFalso ConCodigos(params HttpStatusCode[] codigos) =>
        new((n, _) => Task.FromResult(new HttpResponseMessage(codigos[Math.Min(n, codigos.Length) - 1])));

    public static HandlerFalso Lento(TimeSpan demora) =>
        new(async (_, ct) =>
        {
            await Task.Delay(demora, ct);
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var numero = Interlocked.Increment(ref _llamadas);
        CorrelationIds.Enqueue(request.Headers.TryGetValues(CorrelationIdMiddleware.Encabezado, out var valores)
            ? valores.First()
            : null);
        return _responder(numero, ct);
    }
}

public class PublicadorFalso : IPublicadorMensajes
{
    public ConcurrentQueue<MovimientoRealizado> Publicados { get; } = new();

    public Task PublicarAsync(MovimientoRealizado mensaje, CancellationToken ct = default)
    {
        Publicados.Enqueue(mensaje);
        return Task.CompletedTask;
    }
}
