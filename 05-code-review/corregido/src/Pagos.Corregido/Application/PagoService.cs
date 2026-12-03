using Microsoft.Extensions.Logging;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Application;

// PARA USAR ESTE ARCHIVO
// Qué hace: orquesta el pago: valida, evita el doble cobro, cobra, registra en una transacción y avisa al cliente.
//           No sabe de SQL, HTTP ni SMTP: eso vive en Infrastructure/ detrás de interfaces.
// Dónde va: Application/
// Depende de: IPasarelaPagos, IPagoRepository, INotificador (Interfaces.cs), CalculadoraComision, TimeProvider, ILogger.
// Registrar: builder.Services.AddPagos(builder.Configuration); (ver PagosServiceCollectionExtensions.cs)
public interface IPagoService
{
    Task<ResultadoPago> ProcesarAsync(SolicitudPago solicitud, CancellationToken ct);

    Task<IReadOnlyList<PagoHistorialDto>> ObtenerHistorialAsync(int clienteId, int pagina, int tamanoPagina, CancellationToken ct);
}

public sealed class PagoService : IPagoService
{
    private readonly IPasarelaPagos _pasarela;
    private readonly IPagoRepository _repositorio;
    private readonly INotificador _notificador;
    private readonly CalculadoraComision _comisiones;
    private readonly TimeProvider _reloj;
    private readonly ILogger<PagoService> _logger;

    public PagoService(IPasarelaPagos pasarela, IPagoRepository repositorio, INotificador notificador,
        CalculadoraComision comisiones, TimeProvider reloj, ILogger<PagoService> logger)
    {
        _pasarela = pasarela;
        _repositorio = repositorio;
        _notificador = notificador;
        _comisiones = comisiones;
        _reloj = reloj;
        _logger = logger;
    }

    public async Task<ResultadoPago> ProcesarAsync(SolicitudPago solicitud, CancellationToken ct)
    {
        // PASO 1: validar antes de tocar dinero.
        var errores = SolicitudPagoValidator.Validar(solicitud, _reloj.GetUtcNow());
        if (errores.Count > 0)
            return ResultadoPago.Invalido(errores);

        // PASO 2: idempotencia. Misma clave = mismo resultado y NO se cobra otra vez (reintento, doble clic, timeout).
        // OJO: si la misma clave llega con otro monto, aquí se devuelve el pago original. Para ser estricto, guarda un
        // hash de la solicitud junto a la clave y responde 422 si no coincide.
        var existente = await _repositorio.BuscarPorClaveAsync(solicitud.ClaveIdempotencia, ct);
        if (existente is not null)
        {
            _logger.LogInformation("Clave {Clave} ya procesada en el pago {PagoId}; se devuelve el mismo resultado",
                solicitud.ClaveIdempotencia, existente.Id);
            return ResultadoPago.Aprobado(existente.Id, existente.CodigoAutorizacion);
        }

        // PASO 3: el préstamo existe, es de este cliente y el monto no pasa del saldo. Todo ANTES de cobrar.
        var prestamo = await _repositorio.BuscarPrestamoAsync(solicitud.PrestamoId, solicitud.ClienteId, ct);
        if (prestamo is null)
            return ResultadoPago.Invalido(["El préstamo no existe o no pertenece al cliente."]);
        if (solicitud.Monto > prestamo.SaldoPendiente)
            return ResultadoPago.Invalido(["El monto supera el saldo pendiente del préstamo."]);

        // PASO 4: cobrar. La pasarela recibe la misma clave: si el cliente reintenta, no cobra dos veces.
        var comision = _comisiones.Calcular(solicitud.TipoTarjeta, solicitud.Monto);
        var total = solicitud.Monto + comision;
        _logger.LogInformation("Cobrando {Total} a la tarjeta {Tarjeta} del cliente {ClienteId}",
            total, Tarjeta.Enmascarar(solicitud.NumeroTarjeta), solicitud.ClienteId);

        var cobro = await _pasarela.CobrarAsync(
            new SolicitudCobro(solicitud.ClaveIdempotencia, solicitud.NumeroTarjeta, solicitud.Cvv, solicitud.Vencimiento, total), ct);
        if (!cobro.Aprobado)
        {
            _logger.LogWarning("La pasarela rechazó el cobro de la clave {Clave}: {Motivo}", solicitud.ClaveIdempotencia, cobro.Motivo);
            return ResultadoPago.Rechazado(cobro.Motivo);
        }

        // PASO 5: guardar el pago y rebajar el saldo en UNA transacción (todo o nada). Sin número completo ni CVV.
        // OJO: si esto falla, el cliente reintenta con la MISMA clave: la pasarela devuelve la misma autorización
        // sin volver a cobrar y el pago se guarda en el segundo intento.
        var pago = new Pago
        {
            Id = Guid.NewGuid(),
            ClaveIdempotencia = solicitud.ClaveIdempotencia,
            ClienteId = solicitud.ClienteId,
            PrestamoId = solicitud.PrestamoId,
            Ultimos4Tarjeta = Tarjeta.Ultimos4(solicitud.NumeroTarjeta),
            TipoTarjeta = solicitud.TipoTarjeta,
            Monto = solicitud.Monto,
            Comision = comision,
            CodigoAutorizacion = cobro.CodigoAutorizacion,
            FechaUtc = _reloj.GetUtcNow().UtcDateTime
        };

        try
        {
            await _repositorio.RegistrarAprobadoAsync(pago, ct);
        }
        catch (PagoDuplicadoException)
        {
            // Dos peticiones con la misma clave al mismo tiempo: el índice único dejó pasar solo una. Devolvemos esa.
            var ganador = await _repositorio.BuscarPorClaveAsync(solicitud.ClaveIdempotencia, ct)
                ?? throw new InvalidOperationException($"La clave {solicitud.ClaveIdempotencia} salió duplicada pero no aparece.");
            return ResultadoPago.Aprobado(ganador.Id, ganador.CodigoAutorizacion);
        }

        // PASO 6: avisar. Un correo caído no puede convertir en "error" un pago que ya se cobró.
        await NotificarSinRomperAsync(prestamo.EmailCliente, pago, ct);

        _logger.LogInformation("Pago {PagoId} aprobado con autorización {Autorizacion}", pago.Id, pago.CodigoAutorizacion);
        return ResultadoPago.Aprobado(pago.Id, pago.CodigoAutorizacion);
    }

    public Task<IReadOnlyList<PagoHistorialDto>> ObtenerHistorialAsync(int clienteId, int pagina, int tamanoPagina, CancellationToken ct)
    {
        // OJO: tope de página para que nadie pida 100.000 filas de una vez.
        return _repositorio.ObtenerHistorialAsync(clienteId, Math.Max(pagina, 1), Math.Clamp(tamanoPagina, 1, 100), ct);
    }

    private async Task NotificarSinRomperAsync(string email, Pago pago, CancellationToken ct)
    {
        try
        {
            await _notificador.EnviarComprobanteAsync(email, pago, ct);
        }
        catch (Exception ex)
        {
            // OJO: aquí atrapar todo es a propósito (el correo es secundario), pero se loguea CON la excepción, no se traga.
            // En producción conviene una cola (outbox) para reintentar el correo fuera del request.
            _logger.LogWarning(ex, "No se pudo enviar el comprobante del pago {PagoId}", pago.Id);
        }
    }
}
