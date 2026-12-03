using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Application;

// Entrada del pago ya armada por el controller: la clave sale del header Idempotency-Key y el cliente, del token.
public sealed record SolicitudPago(
    string ClaveIdempotencia,
    int ClienteId,
    int PrestamoId,
    string NumeroTarjeta,
    string Cvv,
    string Vencimiento,
    TipoTarjeta TipoTarjeta,
    decimal Monto)
{
    // OJO: un record imprime TODAS sus propiedades en ToString(). Sin este override, loguear la solicitud filtra
    // la tarjeta y el CVV. Y no la loguees con {@Solicitud} en Serilog: eso lee las propiedades, no ToString().
    public override string ToString() =>
        $"SolicitudPago {{ Clave = {ClaveIdempotencia}, ClienteId = {ClienteId}, PrestamoId = {PrestamoId}, " +
        $"Tarjeta = {Tarjeta.Enmascarar(NumeroTarjeta)}, Monto = {Monto} }}";
}
