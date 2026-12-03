// Fake del notificador para los tests de integración: guarda lo que "se envió" para revisarlo en el Assert.
// Uso: en ApiFactory: services.AddSingleton<INotificador>(Notificador);  y en el test: factory.Notificador.Enviadas

using Transferencias.Api.Application;

namespace Transferencias.Tests.Ayudas;

public class NotificadorFalso : INotificador
{
    public List<Notificacion> Enviadas { get; } = [];

    public Task EnviarAsync(Notificacion notificacion, CancellationToken ct = default)
    {
        Enviadas.Add(notificacion);
        return Task.CompletedTask;
    }
}
