namespace Pagos.Corregido.Domain;

// El pago tal como se guarda en la tabla Pagos.
// OJO: aquí NO existen el número completo ni el CVV. PCI DSS prohíbe guardar el CVV; de la tarjeta solo van los últimos 4.
// VA CONECTADO CON: Infrastructure/CrearTablas.sql (mismas columnas) e Infrastructure/PagoRepository.cs (INSERT con parámetros).
public sealed class Pago
{
    public Guid Id { get; init; }
    public string ClaveIdempotencia { get; init; } = string.Empty;
    public int ClienteId { get; init; }
    public int PrestamoId { get; init; }
    public string Ultimos4Tarjeta { get; init; } = string.Empty;
    public TipoTarjeta TipoTarjeta { get; init; }
    public decimal Monto { get; init; }
    public decimal Comision { get; init; }
    public string CodigoAutorizacion { get; init; } = string.Empty;
    public DateTime FechaUtc { get; init; }
}
