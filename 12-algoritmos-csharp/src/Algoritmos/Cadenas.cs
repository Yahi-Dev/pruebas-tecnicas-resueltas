// PARA USAR ESTE ARCHIVO
// Qué hace: katas de cadenas: palíndromo, anagramas, invertir sin Reverse, contar vocales y palabras,
//           paréntesis balanceados y compresión ("aaabb" -> "a3b2").
// Dónde va: cualquier proyecto (consola, API o librería); no usa paquetes externos.
// Depende de: nada (System.Text y System.Globalization vienen con .NET).
// Registrar: nada; es una clase estática. Uso: Cadenas.EsPalindromo("Anita lava la tina").
// VA CONECTADO CON: Program.cs (demo) y tests/Algoritmos.Tests/CadenasTests.cs.
// OJO: regla de casos borde en todas las katas: null no revienta, devuelve el valor neutro (false, 0, "").
//      Si el evaluador prefiere excepción, pon al inicio: ArgumentNullException.ThrowIfNull(texto);

using System.Globalization;
using System.Text;

namespace Algoritmos;

public static class Cadenas
{
    // ===================== KATA: Palíndromo =====================
    // Enunciado: "Escribe una función que diga si una frase es palíndromo. Ignora mayúsculas, tildes,
    //            espacios y signos: 'Anita lava la tina' sí lo es."
    // Solución: limpio el texto (Normalizar) y comparo con dos punteros que van de los extremos al centro.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: un recorrido para limpiar y medio para comparar; la copia limpia ocupa n.
    // Alternativa: return limpio == Invertir(limpio); (más corto, pero crea otra copia y compara todo).
    // OJO: null -> false; "" -> true (se lee igual al revés). Dilo en voz alta: es una decisión.
    // VA CONECTADO CON: Normalizar (al final de este archivo); cópialos juntos.
    public static bool EsPalindromo(string? texto)
    {
        if (texto is null) return false;

        // PASO 1: dejar solo letras y dígitos, en minúscula y sin tildes.
        var limpio = Normalizar(texto);

        // PASO 2: comparar los extremos y avanzar hacia el centro.
        int inicio = 0, fin = limpio.Length - 1;
        while (inicio < fin)
        {
            if (limpio[inicio] != limpio[fin]) return false;
            inicio++;
            fin--;
        }
        return true;
    }

    // ===================== KATA: Anagramas =====================
    // Enunciado: "Dadas dos palabras, di si son anagramas: mismas letras, las mismas veces, en otro orden.
    //            'Roma' y 'amor' sí lo son."
    // Solución: cuento las letras de la primera (+1) y descuento con las de la segunda (-1).
    //           Si a alguna letra no le queda conteo, no son anagramas. Ignoro mayúsculas, tildes y espacios.
    // Big O: tiempo O(n), espacio O(k) (k = letras distintas; como mucho el tamaño del alfabeto).
    // Por qué: un recorrido por cada texto; leer y escribir en un Dictionary es O(1) promedio.
    // Alternativa: ordenar las dos y comparar -> O(n log n), pero se escribe en una línea:
    //   string.Concat(x.OrderBy(c => c)) == string.Concat(y.OrderBy(c => c))
    // VA CONECTADO CON: Normalizar (al final de este archivo).
    public static bool SonAnagramas(string? a, string? b)
    {
        if (a is null || b is null) return false;

        var x = Normalizar(a);
        var y = Normalizar(b);
        // OJO: si el largo es distinto ya no pueden ser anagramas: sal temprano.
        if (x.Length != y.Length) return false;

        var conteo = new Dictionary<char, int>();
        foreach (var letra in x)
        {
            conteo[letra] = conteo.GetValueOrDefault(letra) + 1;
        }
        foreach (var letra in y)
        {
            if (conteo.GetValueOrDefault(letra) == 0) return false;
            conteo[letra]--;
        }
        return true;
    }

    // ===================== KATA: Invertir un string sin Reverse =====================
    // Enunciado: "Invierte una cadena sin usar Reverse() ni Array.Reverse(): 'hola' -> 'aloh'."
    // Solución: paso el texto a char[] e intercambio los extremos con dos punteros hasta el centro.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: n/2 intercambios; el char[] hace falta porque string es inmutable.
    // Alternativa: recorrer de atrás hacia adelante agregando a un StringBuilder (también O(n)).
    // OJO: nunca armes el resultado con += dentro de un ciclo: cada += crea un string nuevo -> O(n²).
    public static string Invertir(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;

        var letras = texto.ToCharArray();
        for (int i = 0, j = letras.Length - 1; i < j; i++, j--)
        {
            (letras[i], letras[j]) = (letras[j], letras[i]);
        }
        return new string(letras);
    }

    // ===================== KATA: Contar vocales =====================
    // Enunciado: "Cuenta las vocales de un texto, sin importar mayúsculas ni tildes."
    // Solución: recorro el texto y pregunto si cada letra, en minúscula, está en la lista de vocales.
    // Big O: tiempo O(n), espacio O(1).
    // Por qué: un recorrido; buscar en una lista fija de 11 letras cuesta lo mismo sin importar n.
    // CAMBIA AQUÍ: agrega o quita letras si te dan otra regla (ej. contar la 'y').
    private const string Vocales = "aeiouáéíóúü";

    public static int ContarVocales(string? texto)
    {
        if (texto is null) return 0;

        var total = 0;
        foreach (var c in texto)
        {
            if (Vocales.Contains(char.ToLowerInvariant(c))) total++;
        }
        return total;
    }

    // ===================== KATA: Contar palabras =====================
    // Enunciado: "Cuenta las palabras de una frase. Puede traer espacios de más, tabs o saltos de línea."
    // Solución: cuento cada vez que EMPIEZA una palabra: un carácter que no es espacio después de un espacio.
    // Big O: tiempo O(n), espacio O(1).
    // Por qué: un recorrido con un contador y una bandera; no creo arreglos.
    // Alternativa en una línea (crea un arreglo -> espacio O(n)):
    //   texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length
    // OJO: texto.Split(' ').Length falla con espacios dobles: "a  b" da 3.
    public static int ContarPalabras(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return 0;

        var total = 0;
        var dentroDePalabra = false;
        foreach (var c in texto)
        {
            if (char.IsWhiteSpace(c))
            {
                dentroDePalabra = false;
            }
            else if (!dentroDePalabra)
            {
                dentroDePalabra = true;
                total++;
            }
        }
        return total;
    }

    // Variante que suelen pedir después: "¿cuántas veces aparece cada palabra?"
    // Big O: tiempo O(n), espacio O(p) (p = palabras distintas). Dictionary da acceso O(1) promedio.
    // OJO: con StringComparer.OrdinalIgnoreCase, "El" y "el" cuentan como la misma palabra.
    // CAMBIA AQUÍ: agrega separadores si el texto trae otros signos.
    private static readonly char[] Separadores = [' ', '\t', '\r', '\n', ',', '.', ';', ':', '!', '?', '¡', '¿'];

    public static Dictionary<string, int> FrecuenciaDePalabras(string? texto)
    {
        var frecuencia = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(texto)) return frecuencia;

        foreach (var palabra in texto.Split(Separadores, StringSplitOptions.RemoveEmptyEntries))
        {
            frecuencia[palabra] = frecuencia.GetValueOrDefault(palabra) + 1;
        }
        return frecuencia;
    }

    // ===================== KATA: Paréntesis balanceados =====================
    // Enunciado: "Di si los paréntesis, corchetes y llaves de un texto están balanceados:
    //            '{[()()]}' sí; '([)]', '((' y '())' no."
    // Solución: pila. Cada apertura entra; cada cierre tiene que coincidir con la última apertura (el tope).
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: un recorrido; en el peor caso ("((((") todas las aperturas quedan en la pila.
    // Alternativa: si solo hay '()', basta un contador (+1 abre, -1 cierra, nunca negativo) -> espacio O(1).
    // CAMBIA AQUÍ: agrega pares si piden otros símbolos, ej. ['>'] = '<'.
    private static readonly Dictionary<char, char> Pares = new()
    {
        [')'] = '(',
        [']'] = '[',
        ['}'] = '{',
    };

    public static bool EstaBalanceado(string? texto)
    {
        if (texto is null) return false;

        var pila = new Stack<char>();
        foreach (var c in texto)
        {
            if (Pares.ContainsValue(c))
            {
                pila.Push(c);                                  // apertura: entra a la pila
            }
            else if (Pares.TryGetValue(c, out var apertura))   // cierre: debe cerrar la última apertura
            {
                // OJO: pregunta Count antes de Pop; Pop con la pila vacía lanza 'Stack empty.'
                if (pila.Count == 0 || pila.Pop() != apertura) return false;
            }
            // cualquier otro carácter se ignora: "a(b)c" está balanceado
        }

        // SIN ESTO NO FUNCIONA: la pila tiene que terminar vacía. Con "return true", "((" saldría balanceado.
        return pila.Count == 0;
    }

    // ===================== KATA: Compresión de strings =====================
    // Enunciado: "Comprime un texto contando las letras repetidas seguidas: 'aaabb' -> 'a3b2'."
    // Decisión (dila en voz alta): toda letra lleva su número aunque salga una sola vez: "abc" -> "a1b1c1".
    //           Distingue mayúsculas ("aaAA" -> "a2A2") y solo junta letras SEGUIDAS ("aba" -> "a1b1a1").
    // Solución: recorro contando cuántas veces se repite la letra actual; cuando cambia (o se acaba el
    //           texto) escribo letra + conteo y reinicio el contador.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: un recorrido; StringBuilder agrega en O(1) amortizado (con += sería O(n²)).
    // OJO: si el texto trae dígitos ("a2"), el comprimido es ambiguo al descomprimir; menciónalo si preguntan.
    public static string Comprimir(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;

        var sb = new StringBuilder();
        var conteo = 1;
        for (var i = 1; i <= texto.Length; i++)
        {
            // PASO 1: mientras se repita la letra anterior, solo cuento.
            if (i < texto.Length && texto[i] == texto[i - 1])
            {
                conteo++;
                continue;
            }

            // PASO 2: cambió la letra (o se acabó el texto): escribo la anterior con su conteo.
            sb.Append(texto[i - 1]).Append(conteo);
            conteo = 1;
        }
        return sb.ToString();
    }

    // Variante clásica: "si el comprimido no es más corto que el original, devuelve el original".
    // "abc" -> "abc" ("a1b1c1" es más largo); "aabb" -> "aabb" (empate, no gana nada); "aaabb" -> "a3b2".
    public static string ComprimirSiEsMasCorto(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;

        var comprimido = Comprimir(texto);
        return comprimido.Length < texto.Length ? comprimido : texto;
    }

    // Minúsculas, sin tildes y solo letras o dígitos: "¡Ánita, lava!" -> "anitalava".
    // OJO: FormD separa "á" en "a" + tilde, y la tilde (NonSpacingMark) se descarta. La ñ queda como n.
    private static string Normalizar(string texto)
    {
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
