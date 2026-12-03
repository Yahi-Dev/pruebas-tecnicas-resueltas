// PARA USAR ESTE ARCHIVO
// Qué hace: entrega cada domain event a los manejadores que lo atienden. Lo llama BancaDbContext DESPUÉS de guardar.
// Dónde va: Banca.Api/Eventos/
// Agregar un manejador: una clase que herede de ManejadorDeEvento<ElEvento> y una línea en Program.cs:
//   builder.Services.AddScoped<IManejadorDeEvento, MiManejador>();
// OJO: un manejador que falla no deshace la operación (ya está guardada) ni frena a los demás: se registra el
//      error y sigue. Si el aviso TIENE que llegar sí o sí, hace falta el patrón Outbox (ver el README).

using Banca.Domain.Comun;

namespace Banca.Api.Eventos;

public interface IManejadorDeEvento
{
    Task ManejarAsync(IEventoDeDominio evento, CancellationToken ct);
}

// Base para un manejador de UN tipo de evento: los demás los deja pasar.
public abstract class ManejadorDeEvento<TEvento> : IManejadorDeEvento where TEvento : IEventoDeDominio
{
    public Task ManejarAsync(IEventoDeDominio evento, CancellationToken ct) =>
        evento is TEvento delTipo ? AtenderAsync(delTipo, ct) : Task.CompletedTask;

    protected abstract Task AtenderAsync(TEvento evento, CancellationToken ct);
}

public class DespachadorDeEventos(IEnumerable<IManejadorDeEvento> manejadores, ILogger<DespachadorDeEventos> logger)
{
    public async Task PublicarAsync(IReadOnlyCollection<IEventoDeDominio> eventos, CancellationToken ct)
    {
        foreach (var evento in eventos)
        {
            foreach (var manejador in manejadores)
            {
                try
                {
                    await manejador.ManejarAsync(evento, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "El manejador {Manejador} falló con el evento {Evento}",
                        manejador.GetType().Name, evento.GetType().Name);
                }
            }
        }
    }
}
