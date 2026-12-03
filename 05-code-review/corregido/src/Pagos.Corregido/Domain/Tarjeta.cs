namespace Pagos.Corregido.Domain;

// PARA USAR ESTE ARCHIVO
// Qué hace: utilidades de tarjeta sin estado: Luhn, últimos 4 dígitos y enmascarar para logs.
// Dónde va: Domain/
// Depende de: nada.
// Registrar: no hace falta (clase estática).
public static class Tarjeta
{
    // Algoritmo de Luhn: detecta números mal digitados antes de llamar a la pasarela.
    public static bool PasaLuhn(string? numero)
    {
        if (numero is null || numero.Length is < 13 or > 19 || !numero.All(char.IsAsciiDigit))
            return false;

        var suma = 0;
        var duplicar = false;
        for (var i = numero.Length - 1; i >= 0; i--)
        {
            var digito = numero[i] - '0';
            if (duplicar)
            {
                digito *= 2;
                if (digito > 9)
                    digito -= 9;
            }

            suma += digito;
            duplicar = !duplicar;
        }

        return suma % 10 == 0;
    }

    // Lo único de la tarjeta que se guarda en la base de datos.
    public static string Ultimos4(string numero) => numero.Length >= 4 ? numero[^4..] : string.Empty;

    // OJO: usa esto en TODO log, correo o respuesta. Nunca el número completo ni el CVV (PCI DSS).
    public static string Enmascarar(string? numero) =>
        numero is { Length: >= 4 } ? $"**** {numero[^4..]}" : "****";
}
