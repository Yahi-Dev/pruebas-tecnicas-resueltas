// PARA USAR ESTE ARCHIVO
// Qué hace: TimeProvider falso con la hora que tú digas; Avanzar() mueve el reloj sin esperar de verdad.
// Dónde va: proyecto de tests, Ayudas/
// Uso: var reloj = new RelojFalso(new DateTimeOffset(2026, 3, 16, 23, 55, 0, TimeSpan.Zero)); y se pasa donde
//      el código pide un TimeProvider (constructor del servicio o services.AddSingleton<TimeProvider>(reloj)).
// OJO: TimeProvider es una clase abstracta de .NET 8: basta heredar y sobrescribir GetUtcNow().
//      El paquete Microsoft.Extensions.TimeProvider.Testing trae FakeTimeProvider (con timers y Delay); aquí
//      solo se pregunta "qué hora es", así que esta clase alcanza y no suma un paquete.

namespace Transferencias.Tests.Ayudas;

public class RelojFalso(DateTimeOffset horaInicial) : TimeProvider
{
    private DateTimeOffset _ahora = horaInicial.ToUniversalTime();

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Fijar(DateTimeOffset hora) => _ahora = hora.ToUniversalTime();

    public void Avanzar(TimeSpan tiempo) => _ahora = _ahora.Add(tiempo);
}
