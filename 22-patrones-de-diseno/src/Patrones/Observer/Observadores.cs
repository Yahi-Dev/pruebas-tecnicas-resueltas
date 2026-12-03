// PARA USAR ESTE ARCHIVO
// Qué hace: OBSERVER. Cuando se hace una transferencia, TransferenciaService avisa a todos los observadores
//           registrados sin conocerlos: la alerta de transacción grande (para cumplimiento) y el aviso al cliente.
//           Otro observador (auditoría, puntos de lealtad) es una clase nueva y una línea en Registro.cs: el servicio
//           de transferencias no se toca.
// Dónde va: Observer/ (en una API: la interfaz en Application/, los observadores donde estén sus dependencias)
// Registrar: services.AddScoped<ITransferenciaObserver, AlertaTransaccionGrande>(); una línea por observador.
//            Quien pide IEnumerable<ITransferenciaObserver> los recibe todos, en el orden en que se registraron.
// VA CONECTADO CON: Servicios/TransferenciaService.cs (el que avisa) y Singleton/TasaDeCambio.cs (la usa la alerta).

using System.Globalization;
using Microsoft.Extensions.Logging;
using Patrones.Singleton;

namespace Patrones.Observer;

// Lo que reciben los observadores: los datos de la transferencia ya guardada.
public sealed record TransferenciaRealizada(
    string Referencia,
    string CuentaOrigen,
    string TitularOrigen,
    string CuentaDestino,
    decimal Monto,
    decimal SaldoOrigen,
    DateTime Fecha);

public interface ITransferenciaObserver
{
    Task NotificarAsync(TransferenciaRealizada transferencia, CancellationToken ct = default);
}

// Envío de correos o SMS. NotificadorLog solo lo deja en el log; en un banco sería el servicio de mensajería.
public interface INotificador
{
    Task EnviarAsync(string destinatario, string mensaje, CancellationToken ct = default);
}

public class NotificadorLog(ILogger<NotificadorLog> logger) : INotificador
{
    public Task EnviarAsync(string destinatario, string mensaje, CancellationToken ct = default)
    {
        logger.LogInformation("Aviso a {Destinatario}: {Mensaje}", destinatario, mensaje);
        return Task.CompletedTask;
    }
}

public class AlertaTransaccionGrande(TasaDeCambio tasa, INotificador notificador, ILogger<AlertaTransaccionGrande> logger)
    : ITransferenciaObserver
{
    // CAMBIA AQUÍ: el umbral y a quién se avisa. El monto de verdad lo define el área de cumplimiento.
    public const decimal UmbralEnDolares = 10_000m;
    public const string Cumplimiento = "cumplimiento@banco.local";

    public async Task NotificarAsync(TransferenciaRealizada transferencia, CancellationToken ct = default)
    {
        var enDolares = tasa.ADolares(transferencia.Monto);
        if (enDolares < UmbralEnDolares)
            return;

        logger.LogWarning("Transacción grande {Referencia}: {Monto} pesos ({Dolares} USD) desde la cuenta {Cuenta}",
            transferencia.Referencia, transferencia.Monto, enDolares, transferencia.CuentaOrigen);
        await notificador.EnviarAsync(Cumplimiento, string.Create(CultureInfo.InvariantCulture,
            $"Revisar la transferencia {transferencia.Referencia}: {transferencia.Monto:N2} pesos ({enDolares:N2} USD) desde la cuenta {transferencia.CuentaOrigen} de {transferencia.TitularOrigen}."), ct);
    }
}

public class AvisoAlCliente(INotificador notificador) : ITransferenciaObserver
{
    public Task NotificarAsync(TransferenciaRealizada transferencia, CancellationToken ct = default) =>
        notificador.EnviarAsync(transferencia.TitularOrigen, string.Create(CultureInfo.InvariantCulture,
            $"Transferiste {transferencia.Monto:N2} a la cuenta terminada en {transferencia.CuentaDestino[^4..]}. Saldo disponible: {transferencia.SaldoOrigen:N2}."), ct);
}
