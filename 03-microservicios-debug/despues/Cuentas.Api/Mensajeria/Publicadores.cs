// PARA USAR ESTE ARCHIVO
// Qué hace: publica el movimiento en la cola. Dos implementaciones:
//   - PublicadorHttpEnMemoria: el "broker" es Notificaciones.Api (POST /api/cola/mensajes -> Channel). No instala nada.
//   - PublicadorRabbitMq: RabbitMQ real (docker compose up -d).
// Dónde va: Cuentas.Api/Mensajeria/
// Depende de: Compartido (MovimientoRealizado, ColaOptions), RabbitMQ.Client
// Registrar: según "Cola:Tipo" en Program.cs.

using System.Text.Json;
using Compartido;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Cuentas.Api.Mensajeria;

public interface IPublicadorMensajes
{
    Task PublicarAsync(MovimientoRealizado mensaje, CancellationToken ct = default);
}

public class PublicadorHttpEnMemoria : IPublicadorMensajes
{
    private readonly HttpClient _http;
    private readonly IConfiguration _configuracion;

    public PublicadorHttpEnMemoria(HttpClient http, IConfiguration configuracion)
    {
        _http = http;
        _configuracion = configuracion;
    }

    public async Task PublicarAsync(MovimientoRealizado mensaje, CancellationToken ct = default)
    {
        var respuesta = await _http.PostAsJsonAsync("api/cola/mensajes", mensaje, ct);
        respuesta.EnsureSuccessStatusCode();

        // Simulación: un broker real puede entregar el mismo mensaje dos veces.
        // Con el consumidor idempotente el segundo se ignora (míralo en el log de Notificaciones).
        if (_configuracion.GetValue<bool>("Simulacion:DuplicarMensajes"))
            (await _http.PostAsJsonAsync("api/cola/mensajes", mensaje, ct)).EnsureSuccessStatusCode();
    }
}

public sealed class PublicadorRabbitMq : IPublicadorMensajes, IDisposable
{
    private readonly ColaOptions _opciones;
    private readonly object _candado = new();
    private IConnection? _conexion;
    private IModel? _canal;

    public PublicadorRabbitMq(IOptions<ColaOptions> opciones)
    {
        _opciones = opciones.Value;
    }

    public Task PublicarAsync(MovimientoRealizado mensaje, CancellationToken ct = default)
    {
        var cuerpo = JsonSerializer.SerializeToUtf8Bytes(mensaje);

        // OJO: IModel (el canal) no es thread-safe; con un lock alcanza para este volumen.
        lock (_candado)
        {
            _canal ??= CrearCanal();

            var propiedades = _canal.CreateBasicProperties();
            propiedades.Persistent = true;                          // sobrevive a un reinicio de RabbitMQ
            propiedades.MessageId = mensaje.MensajeId.ToString();   // el consumidor lo usa para no repetir
            propiedades.CorrelationId = mensaje.CorrelationId;
            propiedades.ContentType = "application/json";

            _canal.BasicPublish(exchange: "", routingKey: _opciones.NombreCola, basicProperties: propiedades, body: cuerpo);
        }

        return Task.CompletedTask;
    }

    // Una sola conexión para toda la app (abrir una por mensaje es lento y agota recursos).
    // Se crea la primera vez que se usa: si RabbitMQ no está, falla esa publicación y la próxima lo vuelve a intentar.
    private IModel CrearCanal()
    {
        var fabrica = new ConnectionFactory
        {
            HostName = _opciones.Host,
            UserName = _opciones.Usuario,
            Password = _opciones.Clave,
            AutomaticRecoveryEnabled = true
        };

        _conexion ??= fabrica.CreateConnection("cuentas-api");
        var canal = _conexion.CreateModel();

        // VA CONECTADO CON: el QueueDeclare del consumidor. Los dos deben declararla igual (durable: true)
        // o RabbitMQ responde PRECONDITION_FAILED.
        canal.QueueDeclare(_opciones.NombreCola, durable: true, exclusive: false, autoDelete: false);
        return canal;
    }

    public void Dispose()
    {
        _canal?.Dispose();
        _conexion?.Dispose();
    }
}
