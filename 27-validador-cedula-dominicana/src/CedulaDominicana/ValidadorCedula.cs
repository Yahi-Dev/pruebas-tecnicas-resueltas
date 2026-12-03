// PARA USAR ESTE ARCHIVO
// Qué hace: valida la cédula dominicana (11 dígitos, con o sin guiones, dígito verificador con Luhn),
//           dice el motivo si no es válida, la normaliza (solo dígitos) y la formatea (001-1234567-3).
// Dónde va: cualquier proyecto (Domain/ o Application/Comun/); no usa paquetes.
// Depende de: nada.
// Registrar: nada; es una clase estática. Uso: ValidadorCedula.EsValida("001-1234567-3").
// VA CONECTADO CON: CedulaAttribute.cs ([Cedula] para DTOs) y tests/CedulaDominicana.Tests.

namespace CedulaDominicana;

// CAMBIA AQUÍ: si tu API devuelve códigos de error, este enum es el "codigo" de cada caso.
public enum MotivoRechazo
{
    Ninguno,
    Vacia,
    CaracteresNoValidos,
    LongitudIncorrecta,
    GuionesMalPuestos,
    DigitoVerificadorIncorrecto
}

public sealed record ResultadoCedula(bool EsValida, MotivoRechazo Motivo, string Mensaje)
{
    public static readonly ResultadoCedula Valida = new(true, MotivoRechazo.Ninguno, "La cédula es válida.");

    public static ResultadoCedula Invalida(MotivoRechazo motivo, string mensaje) => new(false, motivo, mensaje);
}

public static class ValidadorCedula
{
    public const int CantidadDigitos = 11;

    public static bool EsValida(string? cedula) => Validar(cedula).EsValida;

    public static ResultadoCedula Validar(string? cedula)
    {
        // PASO 1: vacía (null, "" o solo espacios).
        if (string.IsNullOrWhiteSpace(cedula))
            return ResultadoCedula.Invalida(MotivoRechazo.Vacia, "La cédula es obligatoria.");

        // PASO 2: solo números y guiones; los espacios de alrededor no cuentan.
        // OJO: char.IsAsciiDigit y no char.IsDigit: IsDigit también acepta dígitos árabes o de ancho completo ("０").
        var texto = cedula.Trim();
        if (!texto.All(c => char.IsAsciiDigit(c) || c == '-'))
            return ResultadoCedula.Invalida(MotivoRechazo.CaracteresNoValidos, "La cédula solo puede tener números y guiones.");

        // PASO 3: exactamente 11 dígitos.
        var digitos = texto.Replace("-", string.Empty);
        if (digitos.Length != CantidadDigitos)
            return ResultadoCedula.Invalida(MotivoRechazo.LongitudIncorrecta,
                $"La cédula debe tener {CantidadDigitos} dígitos y tiene {digitos.Length}.");

        // PASO 4: si trae guiones, solo en su lugar: 001-1234567-3 (3, 7 y 1 dígitos).
        // OJO: decidí validar el formato. "0011-234567-3" o "001-12345673" se rechazan aunque los 11 dígitos
        //      sean correctos. Si el enunciado acepta guiones en cualquier lugar, borra este paso.
        if (texto.Contains('-') && !(texto.Length == 13 && texto[3] == '-' && texto[11] == '-'))
            return ResultadoCedula.Invalida(MotivoRechazo.GuionesMalPuestos, "Los guiones van así: 001-1234567-3.");

        // PASO 5: el último dígito tiene que ser el que da el algoritmo con los 10 primeros.
        if (CalcularDigitoVerificador(digitos[..10]) != digitos[10] - '0')
            return ResultadoCedula.Invalida(MotivoRechazo.DigitoVerificadorIncorrecto,
                "El dígito verificador no corresponde; revisa que la cédula esté bien escrita.");

        return ResultadoCedula.Valida;
    }

    // Luhn: pesos 1,2,1,2... de izquierda a derecha; si el producto es de dos cifras se suman sus cifras
    // (igual que restar 9); el verificador es lo que le falta a la suma para llegar a la siguiente decena.
    // Ejemplo: 0011234567 -> suma 27 -> (10 - 7) % 10 = 3 -> 001-1234567-3.
    public static int CalcularDigitoVerificador(string diezDigitos)
    {
        if (diezDigitos is null || diezDigitos.Length != 10 || !diezDigitos.All(char.IsAsciiDigit))
            throw new ArgumentException("Se esperan exactamente 10 dígitos.", nameof(diezDigitos));

        var suma = 0;
        for (var i = 0; i < 10; i++)
        {
            var digito = diezDigitos[i] - '0';      // '7' - '0' = 7 (sin int.Parse)
            var peso = i % 2 == 0 ? 1 : 2;           // posición 1, 3, 5... peso 1; posición 2, 4, 6... peso 2
            var producto = digito * peso;
            suma += producto > 9 ? producto - 9 : producto;   // 14 -> 1 + 4 = 5 = 14 - 9
        }

        // OJO: el % 10 final hace falta cuando la suma ya es múltiplo de 10: (10 - 0) sería 10 y el verificador es 0.
        return (10 - suma % 10) % 10;
    }

    // Quita guiones y espacios. Úsalo para GUARDAR (solo dígitos, char(11) en la base) después de validar.
    // OJO: no valida; Normalizar("abc") devuelve "abc".
    public static string Normalizar(string? cedula) =>
        cedula is null ? string.Empty : string.Concat(cedula.Where(c => c != '-' && !char.IsWhiteSpace(c)));

    // "00112345673" -> "001-1234567-3" (para mostrar). Acepta también la cédula ya formateada.
    public static string Formatear(string? cedula)
    {
        var digitos = Normalizar(cedula);
        if (digitos.Length != CantidadDigitos || !digitos.All(char.IsAsciiDigit))
            throw new ArgumentException($"Para formatear se esperan {CantidadDigitos} dígitos.", nameof(cedula));

        return $"{digitos[..3]}-{digitos[3..10]}-{digitos[10]}";
    }
}
