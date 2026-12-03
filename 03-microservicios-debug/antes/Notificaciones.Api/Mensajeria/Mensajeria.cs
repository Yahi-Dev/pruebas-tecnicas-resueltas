// PARA USAR ESTE ARCHIVO
// Qué hace: cola en memoria (Channel), consumidores (memoria y RabbitMQ), procesador de movimientos
//           y registro de notificaciones enviadas.
// Dónde va: Notificaciones.Api/Mensajeria/
// Depende de: Contratos/MovimientoRealizado.cs, RabbitMQ.Client
// Registrar: ver Program.cs.

using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using Contratos;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notificaciones.Api.Mensajeria;

public class RegistroNotificaciones
{
    private readonly ConcurrentQueue<string> _enviadas = new();

    public void Agregar(string texto) => _enviadas.Enqueue($"{DateTime.UtcNow:HH:mm:ss} {texto}");

    public IReadOnlyCollection<string> Todas() => _enviadas.ToArray();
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

    public ProcesadorMovimientos(RegistroNotificaciones registro)
    {
        _registro = registro;
    }

    public Task ProcesarAsync(MovimientoRealizado mensaje)
    {
        _registro.Agregar($"Correo a {mensaje.NumeroCuenta}: {mensaje.Tipo} de {mensaje.Monto:N2}. Saldo: {mensaje.SaldoNuevo:N2}");
        return Task.CompletedTask;
    }
}

public class ConsumidorEnMemoria : BackgroundService
{
    private readonly ColaEnMemoria _cola;
    private readonly IServiceScopeFactory _scopes;

    public ConsumidorEnMemoria(ColaEnMemoria cola, IServiceScopeFactory scopes)
    {
        _cola = cola;
        _scopes = scopes;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var mensaje in _cola.LeerTodo(stoppingToken))
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ProcesadorMovimientos>().ProcesarAsync(mensaje);
            }
            catch
            {
            }
        }
    }
}

public class ConsumidorRabbitMq : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private IConnection? _conexion;
    private IModel? _canal;

    public ConsumidorRabbitMq(IServiceScopeFactory scopes)
    {
        _scopes = scopes;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var fabrica = new ConnectionFactory { HostName = "localhost", DispatchConsumersAsync = true };
        _conexion = fabrica.CreateConnection();
        _canal = _conexion.CreateModel();
        _canal.QueueDeclare("movimientos", durable: false, exclusive: false, autoDelete: false);

        var consumidor = new AsyncEventingBasicConsumer(_canal);
        consumidor.Received += async (_, evento) =>
        {
            var mensaje = JsonSerializer.Deserialize<MovimientoRealizado>(evento.Body.Span)!;
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ProcesadorMovimientos>().ProcesarAsync(mensaje);
        };

        _canal.BasicConsume("movimientos", autoAck: true, consumidor);
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _canal?.Dispose();
        _conexion?.Dispose();
        base.Dispose();
    }
}
