using System.Text.Json.Serialization;

namespace Pagos.Corregido.Domain;

// Enum en vez de strings mágicos ("VISA", "AMEX"). El atributo hace que el JSON acepte "Visa" en vez de 1.
// OJO: empieza en 1 para que un valor que no llegó (0) no pase como Visa; el validador lo rechaza.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipoTarjeta
{
    Visa = 1,
    Mastercard = 2,
    Amex = 3
}
