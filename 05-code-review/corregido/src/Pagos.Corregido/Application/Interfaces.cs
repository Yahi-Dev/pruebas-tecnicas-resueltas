using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Application;

// PARA USAR ESTE ARCHIVO
// Qué hace: contratos que necesita PagoService (pasarela, BD y correo). Gracias a esto se prueba con Moq, sin BD ni red (DIP).
// Dónde va: Application/ (las implementaciones van en Infrastructure/).
// Depende de: Pago, Tarjeta.
// Registrar: cada implementación en PagosServiceCollectionExtensions.AddPagos.
public interface IPasarelaPagos
{
    // OJO: si la pasarela no responde o da 5xx, esto lanza excepción; NO devuelve "rechazado" (no sabemos si cobró).
    Task<RespuestaCobro> CobrarAsync(SolicitudCobro cobro, CancellationToken ct);
}

public interface IPagoRepository
{
    Task<Pago?> BuscarPorClaveAsync(string claveIdempotencia, CancellationToken ct);

    Task<PrestamoCliente?> BuscarPrestamoAsync(int prestamoId, int clienteId, CancellationToken ct);

    // Inserta el pago y rebaja el saldo en UNA transacción. Lanza PagoDuplicadoException si la clave ya existe.
    Task RegistrarAprobadoAsync(Pago pago, CancellationToken ct);

    Task<IReadOnlyList<PagoHistorialDto>> ObtenerHistorialAsync(int clienteId, int pagina, int tamanoPagina, CancellationToken ct);
}

public interface INotificador
{
    Task EnviarComprobanteAsync(string email, Pago pago, CancellationToken ct);
}

public sealed record SolicitudCobro(string ClaveIdempotencia, string NumeroTarjeta, string Cvv, string Vencimiento, decimal Total)
{
    // Mismo cuidado que en SolicitudPago: que un log accidental no muestre la tarjeta ni el CVV.
    public override string ToString() =>
        $"SolicitudCobro {{ Clave = {ClaveIdempotencia}, Tarjeta = {Tarjeta.Enmascarar(NumeroTarjeta)}, Total = {Total} }}";
}

public sealed record RespuestaCobro(bool Aprobado, string CodigoAutorizacion, string Motivo);

// Clases con init (no records posicionales) para que Dapper mapee por nombre de columna sin importar el orden.
public sealed class PrestamoCliente
{
    public int PrestamoId { get; init; }
    public int ClienteId { get; init; }
    public decimal SaldoPendiente { get; init; }
    public string EmailCliente { get; init; } = string.Empty;
}

public sealed class PagoHistorialDto
{
    public Guid Id { get; init; }
    public int PrestamoId { get; init; }
    public string DescripcionPrestamo { get; init; } = string.Empty;
    public decimal Monto { get; init; }
    public decimal Comision { get; init; }
    public string Ultimos4Tarjeta { get; init; } = string.Empty;
    public DateTime FechaUtc { get; init; }
}

// Excepción específica (no un Exception genérico): quien la atrapa sabe exactamente qué pasó.
public sealed class PagoDuplicadoException(string claveIdempotencia)
    : Exception($"Ya existe un pago con la clave de idempotencia '{claveIdempotencia}'.");
