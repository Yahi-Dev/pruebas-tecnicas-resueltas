// PARA USAR ESTE ARCHIVO
// Qué hace: consumidores en segundo plano. Leen la cola y llaman a ProcesadorMovimientos.
//   - ConsumidorEnMemoria: lee el Channel. Si falla un mensaje lo registra en el log (no lo traga).
//   - ConsumidorRabbitMq: ack manual (solo confirma si se procesó bien) y reintenta la conexión al arrancar.
// Dónde va: Notificaciones.Api/Mensajeria/
// Depende de: ProcesadorMovimientos, ColaEnMemoria, Compartido (ColaOptions), RabbitMQ.Client
// Registrar: builder.Services.AddHostedService<...>() según "Cola:Tipo" en Program.cs.

using System.Text.Json;
using Compartido;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Notificaciones.Api.Mensajeria;

public class ConsumidorEnMemoria : BackgroundService
{
    private readonly ColaEnMemoria _cola;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ConsumidorEnMemoria> _logger;

    public ConsumidorEnMemoria(ColaEnMemoria cola, IServiceScopeFactory scopes, ILogger<ConsumidorEnMemoria> logger)
    {
        _cola = cola;
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var mensaje in _cola.LeerTodo(stoppingToken))
        {
            try
            {
                // SIN ESTO NO FUNCIONA: un BackgroundService es Singleton y ProcesadorMovimientos es Scoped
                // ("Cannot consume scoped service from singleton"). Por eso se crea un scope por mensaje.
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ProcesadorMovimientos>().ProcesarAsync(mensaje);
            }
            catch (Exception ex)
            {
                // Se registra y se sigue con el próximo: un mensaje malo no debe detener al consumidor.
                _logger.LogError(ex, "Error procesando el mensaje {MensajeId} (CorrelationId {CorrelationId})",
                    mensaje.MensajeId, mensaje.CorrelationId);
            }
        }
    }
}

public class ConsumidorRabbitMq : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ColaOptions _opciones;
    private readonly ILogger<ConsumidorRabbitMq> _logger;
    private IConnection? _conexion;
    private IModel? _canal;

    public ConsumidorRabbitMq(IServiceScopeFactory scopes, IOptions<ColaOptions> opciones, ILogger<ConsumidorRabbitMq> logger)
    {
        _scopes = scopes;
        _opciones = opciones.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // OJO: sin este Yield la conexión (que es bloqueante) frena el arranque de toda la API.
        await Task.Yield();

        var fabrica = new ConnectionFactory
        {
            HostName = _opciones.Host,
            UserName = _opciones.Usuario,
            Password = _opciones.Clave,
            DispatchConsumersAsync = true,      // SIN ESTO NO FUNCIONA: AsyncEventingBasicConsumer no recibe nada.
            AutomaticRecoveryEnabled = true
        };

        // RabbitMQ puede tardar en levantar (sobre todo con docker compose): se reintenta en vez de tumbar el servicio.
        while (_conexion is null && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                _conexion = fabrica.CreateConnection("notificaciones-api");
            }
            catch (BrokerUnreachableException ex)
            {
                _logger.LogWarning("RabbitMQ no responde en {Host}: {Error}. Reintento en 5 segundos",
                    _opciones.Host, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        if (_conexion is null)
            return;

        _canal = _conexion.CreateModel();
        _canal.QueueDeclare(_opciones.NombreCola, durable: true, exclusive: false, autoDelete: false);
        _canal.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

        var consumidor = new AsyncEventingBasicConsumer(_canal);
        consumidor.Received += (_, entrega) => ProcesarEntregaAsync(entrega);

        // autoAck: false -> el mensaje solo sale de la cola cuando hacemos BasicAck.
        _canal.BasicConsume(_opciones.NombreCola, autoAck: false, consumidor);
        _logger.LogInformation("Escuchando la cola {Cola} en {Host}", _opciones.NombreCola, _opciones.Host);
    }

    private async Task ProcesarEntregaAsync(BasicDeliverEventArgs entrega)
    {
        try
        {
            var mensaje = JsonSerializer.Deserialize<MovimientoRealizado>(entrega.Body.Span)
                          ?? throw new JsonException("Mensaje vacío");

            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ProcesadorMovimientos>().ProcesarAsync(mensaje);

            _canal!.BasicAck(entrega.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            // Primer fallo: vuelve a la cola. Si ya era un reintento se descarta para no ciclar
            // (en producción iría a una dead-letter queue para revisarlo).
            _logger.LogError(ex, "Error procesando el mensaje {MensajeId} (CorrelationId {CorrelationId})",
                entrega.BasicProperties?.MessageId, entrega.BasicProperties?.CorrelationId);
            _canal!.BasicNack(entrega.DeliveryTag, multiple: false, requeue: !entrega.Redelivered);
        }
    }

    public override void Dispose()
    {
        _canal?.Dispose();
        _conexion?.Dispose();
        base.Dispose();
    }
}
