namespace Pagos.Corregido.Application;

public enum EstadoPago
{
    Aprobado,
    Rechazado,
    Invalido
}

// Resultado explícito en vez de bool: el controller distingue aprobado, rechazado por el banco o datos inválidos.
// VA CONECTADO CON: Api/PagosController.cs (switch que lo traduce a 200 / 422 / 400).
public sealed record ResultadoPago(EstadoPago Estado, Guid? PagoId, string? CodigoAutorizacion, IReadOnlyList<string> Errores)
{
    public static ResultadoPago Aprobado(Guid pagoId, string codigoAutorizacion) =>
        new(EstadoPago.Aprobado, pagoId, codigoAutorizacion, []);

    public static ResultadoPago Rechazado(string motivo) =>
        new(EstadoPago.Rechazado, null, null, [motivo]);

    public static ResultadoPago Invalido(IReadOnlyList<string> errores) =>
        new(EstadoPago.Invalido, null, null, errores);
}
