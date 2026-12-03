// PARA USAR ESTE ARCHIVO
// Qué hace: procesa cada movimiento UNA sola vez aunque llegue repetido (consumidor idempotente),
//           guarda las notificaciones "enviadas" y la cola en memoria (Channel).
// Dónde va: Notificaciones.Api/Mensajeria/
// Depende de: Compartido (MovimientoRealizado).
// Registrar: ver Program.cs (RegistroNotificaciones, MensajesProcesados y ColaEnMemoria son Singleton).

using System.Collections.Concurrent;
using System.Threading.Channels;
using Compartido;

namespace Notificaciones.Api.Mensajeria;

public class RegistroNotificaciones
{
    private readonly ConcurrentQueue<string> _enviadas = new();

    public void Agregar(string texto) => _enviadas.Enqueue($"{DateTime.UtcNow:HH:mm:ss} {texto}");

    public IReadOnlyCollection<string> Todas() => _enviadas.ToArray();
}

// En memoria para el ejemplo. En producción: tabla MensajesProcesados(MensajeId PK) y se inserta
// en la MISMA transacción que el trabajo (patrón Inbox). La PK es la que frena el duplicado.
public class MensajesProcesados
{
    private readonly ConcurrentDictionary<Guid, DateTime> _ids = new();

    // TryAdd es atómico: si llegan dos copias a la vez, solo una gana.
    public bool IntentarRegistrar(Guid mensajeId) => _ids.TryAdd(mensajeId, DateTime.UtcNow);

    public void Quitar(Guid mensajeId) => _ids.TryRemove(mensajeId, out _);
}

public class ColaEnMemoria
{
    private readonly Channel<MovimientoRealizado> _canal = Channel.CreateUnbounded<MovimientoRealizado>();

    public void Encolar(MovimientoRealizado mensaje) => _canal.Writer.TryWrite(mensaje);

    public IAsyncEnumerable<MovimientoRealizado> LeerTodo(CancellationToken ct) => _canal.Reader.ReadAllAsync(ct);
}

public class ProcesadorMovimientos
{
    private readonly RegistroNotificaciones _registro;
    private readonly MensajesProcesados _procesados;
    private readonly ILogger<ProcesadorMovimientos> _logger;

    public ProcesadorMovimientos(RegistroNotificaciones registro, MensajesProcesados procesados, ILogger<ProcesadorMovimientos> logger)
    {
        _registro = registro;
        _procesados = procesados;
        _logger = logger;
    }

    // Devuelve false si el mensaje ya se había procesado.
    public Task<bool> ProcesarAsync(MovimientoRealizado mensaje)
    {
        // Sin HttpContext (viene de la cola): el CorrelationId sale del propio mensaje.
        using var scope = _logger.BeginScope("CorrelationId:{CorrelationId} MensajeId:{MensajeId}",
            mensaje.CorrelationId, mensaje.MensajeId);

        if (!_procesados.IntentarRegistrar(mensaje.MensajeId))
        {
            _logger.LogInformation("Mensaje repetido, se ignora");
            return Task.FromResult(false);
        }

        try
        {
            _registro.Agregar($"Correo a {mensaje.NumeroCuenta}: {mensaje.Tipo} de {mensaje.Monto:N2}. Saldo: {mensaje.SaldoNuevo:N2}");
            _logger.LogInformation("Correo enviado a la cuenta {Cuenta}", mensaje.NumeroCuenta);
            return Task.FromResult(true);
        }
        catch
        {
            // OJO: si falló, se libera el id para que el reintento sí lo procese.
            _procesados.Quitar(mensaje.MensajeId);
            throw;
        }
    }
}
