using System.Globalization;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Application;

// PARA USAR ESTE ARCHIVO
// Qué hace: valida la solicitud ANTES de tocar dinero: clave, ids, monto, marca, tarjeta (Luhn), CVV y vencimiento.
// Dónde va: Application/
// Depende de: SolicitudPago, Tarjeta, TipoTarjeta.
// Registrar: no hace falta (estática y pura). Si usas FluentValidation, cada if de aquí es un RuleFor.
public static class SolicitudPagoValidator
{
    // CAMBIA AQUÍ: límites del negocio (en el PR eran números mágicos dentro del servicio).
    public const decimal MontoMaximo = 500_000m;
    public const int LargoMaximoClave = 64;

    public static IReadOnlyList<string> Validar(SolicitudPago s, DateTimeOffset ahoraUtc)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(s.ClaveIdempotencia) || s.ClaveIdempotencia.Length > LargoMaximoClave)
            errores.Add($"El header Idempotency-Key es obligatorio (máximo {LargoMaximoClave} caracteres).");

        if (s.ClienteId <= 0 || s.PrestamoId <= 0)
            errores.Add("El cliente y el préstamo son obligatorios.");

        if (s.Monto <= 0 || s.Monto > MontoMaximo)
            errores.Add($"El monto debe ser mayor que 0 y no pasar de {MontoMaximo}.");
        else if (decimal.Round(s.Monto, 2) != s.Monto)
            errores.Add("El monto no puede tener más de 2 decimales.");

        if (!Enum.IsDefined(s.TipoTarjeta))
            errores.Add("Tipo de tarjeta no soportado.");

        if (!Tarjeta.PasaLuhn(s.NumeroTarjeta))
            errores.Add("El número de tarjeta no es válido.");

        // OJO: Amex usa CVV de 4 dígitos; Visa y Mastercard, de 3.
        if (s.Cvv is not { Length: 3 or 4 } || !s.Cvv.All(char.IsAsciiDigit))
            errores.Add("El CVV no es válido.");

        if (!VencimientoVigente(s.Vencimiento, ahoraUtc))
            errores.Add("La tarjeta está vencida o el vencimiento no viene como MM/AA.");

        return errores;
    }

    private static bool VencimientoVigente(string? vencimiento, DateTimeOffset ahoraUtc)
    {
        if (!DateTime.TryParseExact(vencimiento, "MM/yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes))
            return false;

        // La tarjeta sirve hasta el último día del mes impreso.
        var primerDiaMesSiguiente = new DateTime(mes.Year, mes.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        return ahoraUtc.UtcDateTime < primerDiaMesSiguiente;
    }
}
