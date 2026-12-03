// PARA USAR ESTE ARCHIVO
// Qué hace: publica el movimiento en la cola. Dos implementaciones: RabbitMQ y "memoria"
//           (en memoria el broker es Notificaciones.Api: se le manda el mensaje por HTTP y lo encola en un Channel).
// Dónde va: Cuentas.Api/Mensajeria/
// Depende de: Contratos/MovimientoRealizado.cs, RabbitMQ.Client
// Registrar: según "Cola:Tipo" en Program.cs.

using System.Net.Http.Json;
using System.Text.Json;
using Contratos;
using RabbitMQ.Client;

namespace Cuentas.Api.Mensajeria;

public interface IPublicadorMensajes
{
    Task PublicarAsync(MovimientoRealizado mensaje);
}

public class PublicadorHttpEnMemoria : IPublicadorMensajes
{
    private readonly IHttpClientFactory _fabricaHttp;
    private readonly IConfiguration _configuracion;

    public PublicadorHttpEnMemoria(IHttpClientFactory fabricaHttp, IConfiguration configuracion)
    {
        _fabricaHttp = fabricaHttp;
        _configuracion = configuracion;
    }

    public async Task PublicarAsync(MovimientoRealizado mensaje)
    {
        var http = _fabricaHttp.CreateClient("notificaciones");
        await http.PostAsJsonAsync("/api/cola/mensajes", mensaje);

        // Simulación: un broker real a veces entrega el mismo mensaje dos veces (entrega "al menos una vez").
        if (_configuracion.GetValue<bool>("Simulacion:DuplicarMensajes"))
            await http.PostAsJsonAsync("/api/cola/mensajes", mensaje);
    }
}

public class PublicadorRabbitMq : IPublicadorMensajes
{
    public Task PublicarAsync(MovimientoRealizado mensaje)
    {
        var fabrica = new ConnectionFactory { HostName = "localhost" };
        using var conexion = fabrica.CreateConnection();
        using var canal = conexion.CreateModel();
        canal.QueueDeclare("movimientos", durable: false, exclusive: false, autoDelete: false);

        var cuerpo = JsonSerializer.SerializeToUtf8Bytes(mensaje);
        canal.BasicPublish(exchange: "", routingKey: "movimientos", basicProperties: null, body: cuerpo);
        return Task.CompletedTask;
    }
}
