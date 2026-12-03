using System.Text.RegularExpressions;

namespace ClientesMvc.Validaciones;

// Cédula dominicana: 11 dígitos, con o sin guiones (001-1234567-8 o 00112345678).
public static class Cedulas
{
    // CAMBIA AQUÍ: el formato si el documento es otro (RNC = 9 dígitos, pasaporte...).
    public const string Patron = @"^\d{3}-?\d{7}-?\d$";

    // "001-1234567-8" -> "00112345678". Así se guarda y así se compara para la regla de cédula única.
    public static string Normalizar(string? valor) => Regex.Replace(valor ?? "", @"\D", "");

    // "00112345678" -> "001-1234567-8" para mostrar.
    public static string Formatear(string? valor)
    {
        var digitos = Normalizar(valor);
        return digitos.Length == 11 ? $"{digitos[..3]}-{digitos[3..10]}-{digitos[10..]}" : valor ?? "";
    }
}
