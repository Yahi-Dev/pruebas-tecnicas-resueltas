// PARA USAR ESTE ARCHIVO
// Qué hace: la transferencia entre dos cuentas. Junta tres patrones: UNIT OF WORK (los dos saldos y la transacción
//           se guardan juntos o no se guarda nada), OBSERVER (avisa a los observadores después de guardar) y el
//           repositorio con su DECORATOR de log, que el servicio usa sin saberlo.
// Dónde va: Servicios/ (en una API, Application/)
// Registrar: services.AddScoped<TransferenciaService>();
// OJO: dos transferencias a la vez desde la misma cuenta pueden leer el mismo saldo. Para eso está la concurrencia
//      optimista con rowversion del proyecto 08.

using System.Globalization;
using Microsoft.Extensions.Logging;
using Patrones.Dominio;
using Patrones.Observer;
using Patrones.Repositorio;

namespace Patrones.Servicios;

public class TransferenciaService(
    IUnitOfWork unidad,
    IEnumerable<ITransferenciaObserver> observadores,
    TimeProvider reloj,
    ILogger<TransferenciaService> logger)
{
    public async Task<TransferenciaRealizada> TransferirAsync(string cuentaOrigen, string cuentaDestino, decimal monto,
        CancellationToken ct = default)
    {
        // PASO 1: las reglas.
        if (monto <= 0)
            throw new ArgumentOutOfRangeException(nameof(monto), "El monto tiene que ser mayor que cero.");
        if (cuentaOrigen == cuentaDestino)
            throw new InvalidOperationException("La cuenta de origen y la de destino son la misma.");

        var origen = await unidad.Cuentas.ObtenerPorNumeroAsync(cuentaOrigen, ct)
            ?? throw new KeyNotFoundException($"No existe la cuenta {cuentaOrigen}.");
        var destino = await unidad.Cuentas.ObtenerPorNumeroAsync(cuentaDestino, ct)
            ?? throw new KeyNotFoundException($"No existe la cuenta {cuentaDestino}.");
        if (!origen.Activa || !destino.Activa)
            throw new InvalidOperationException("Las dos cuentas tienen que estar activas.");
        if (origen.Saldo < monto)
            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture,
                $"Saldo insuficiente en la cuenta {origen.Numero}. Disponible: {origen.Saldo:N2}, solicitado: {monto:N2}."));

        // PASO 2: los cambios, todavía solo en memoria.
        var ahora = reloj.GetUtcNow().UtcDateTime;
        origen.Saldo -= monto;
        destino.Saldo += monto;
        origen.UltimoMovimiento = ahora;
        destino.UltimoMovimiento = ahora;
        var transaccion = new Transaccion
        {
            Referencia = "TRF-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
            CuentaOrigenId = origen.Id,
            CuentaDestinoId = destino.Id,
            Monto = monto,
            Fecha = ahora
        };
        unidad.Transacciones.Agregar(transaccion);

        // PASO 3: UNIT OF WORK. Un solo guardado = una sola transacción en la base.
        await unidad.GuardarCambiosAsync(ct);

        // PASO 4: OBSERVER. Siempre después de guardar: nunca avisar de algo que al final no se guardó.
        var realizada = new TransferenciaRealizada(transaccion.Referencia, origen.Numero, origen.Titular, destino.Numero,
            monto, origen.Saldo, ahora);
        foreach (var observador in observadores)
        {
            // OJO: si un aviso falla (el correo está caído), la transferencia ya está hecha: se anota el error y se
            //      sigue con los demás. Sin este try/catch, el cliente vería un error de algo que sí se hizo.
            try
            {
                await observador.NotificarAsync(realizada, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "El observador {Observador} falló con la transferencia {Referencia}",
                    observador.GetType().Name, realizada.Referencia);
            }
        }

        return realizada;
    }
}
