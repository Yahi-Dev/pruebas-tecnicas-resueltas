using Banca.Api.Eventos;
using Banca.Domain.Comun;

namespace Banca.Tests;

// Un manejador de prueba que guarda todo lo que le llega, para ver qué eventos salieron y en qué orden.
public sealed class CapturaDeEventos : IManejadorDeEvento
{
    public List<IEventoDeDominio> Recibidos { get; } = [];

    public Task ManejarAsync(IEventoDeDominio evento, CancellationToken ct)
    {
        Recibidos.Add(evento);
        return Task.CompletedTask;
    }
}
