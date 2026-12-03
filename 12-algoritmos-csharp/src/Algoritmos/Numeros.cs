// PARA USAR ESTE ARCHIVO
// Qué hace: katas de números: FizzBuzz, número primo y Fibonacci (recursivo, iterativo y con memo).
// Dónde va: cualquier proyecto; no usa paquetes externos.
// Depende de: nada.
// Registrar: nada; es una clase estática. Uso: Numeros.EsPrimo(97).
// VA CONECTADO CON: Program.cs (demo) y tests/Algoritmos.Tests/NumerosTests.cs.

namespace Algoritmos;

public static class Numeros
{
    // ===================== KATA: FizzBuzz =====================
    // Enunciado: "Imprime los números del 1 al n. Si es múltiplo de 3 escribe 'Fizz', si es de 5 'Buzz'
    //            y si es de ambos 'FizzBuzz'."
    // Solución: pregunto primero por 15 (múltiplo de 3 y de 5 a la vez), luego por 3 y luego por 5.
    // Big O: tiempo O(n), espacio O(n) por la lista (O(1) por cada número).
    // Por qué: un ciclo de 1 a n con trabajo constante en cada vuelta.
    // Alternativa con switch de tuplas:
    //   (numero % 3, numero % 5) switch { (0, 0) => "FizzBuzz", (0, _) => "Fizz", (_, 0) => "Buzz", _ => numero.ToString() }
    // OJO: el orden importa. Si preguntas primero por 3, el 15 sale "Fizz" y no "FizzBuzz".
    public static string FizzBuzz(int numero)
    {
        if (numero % 15 == 0) return "FizzBuzz";
        if (numero % 3 == 0) return "Fizz";
        if (numero % 5 == 0) return "Buzz";
        return numero.ToString();
    }

    // CAMBIA AQUÍ: si piden imprimir directo, cambia resultado.Add(...) por Console.WriteLine(...).
    public static List<string> FizzBuzzHasta(int n)
    {
        var resultado = new List<string>();
        for (var i = 1; i <= n; i++)
        {
            resultado.Add(FizzBuzz(i));
        }
        return resultado;   // con n <= 0 devuelve la lista vacía
    }

    // ===================== KATA: Número primo =====================
    // Enunciado: "Di si un número es primo (solo se divide entre 1 y entre sí mismo)."
    // Solución: descarto los menores de 2 y los pares; pruebo divisores impares solo hasta la raíz cuadrada.
    // Big O: tiempo O(√n), espacio O(1).
    // Por qué: si n = a × b, uno de los dos es <= √n. Si no hay divisor hasta √n, no hay ninguno.
    // Alternativa: probar de 2 a n - 1 -> O(n). Para TODOS los primos hasta N: Criba de Eratóstenes, O(n log log n).
    public static bool EsPrimo(int n)
    {
        if (n < 2) return false;        // 0, 1 y negativos no son primos
        if (n == 2) return true;
        if (n % 2 == 0) return false;

        // OJO: (long) evita que i * i se desborde cuando n está cerca de int.MaxValue.
        for (var i = 3; (long)i * i <= n; i += 2)
        {
            if (n % i == 0) return false;
        }
        return true;
    }

    // ===================== KATA: Fibonacci =====================
    // Enunciado: "Devuelve el n-ésimo número de Fibonacci: 0, 1, 1, 2, 3, 5, 8, 13... F(n) = F(n-1) + F(n-2)."
    // En la entrevista: escribe la recursiva, explica por qué es lenta y mejórala con memo o con un ciclo.
    // OJO: long aguanta hasta F(92). F(93) se desborda (sale negativo); para más usa System.Numerics.BigInteger.

    // Recursiva: igual a la definición, pero recalcula lo mismo muchísimas veces.
    // Big O: tiempo O(2^n), espacio O(n).
    // Por qué: cada llamada abre dos más (árbol binario de llamadas); la pila llega a n de profundidad.
    //          F(40) ya tarda segundos y F(50) no termina en una entrevista.
    public static long FibonacciRecursivo(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        // SIN ESTO NO FUNCIONA: el caso base. Sin él la recursión no para y el proceso muere con 'Stack overflow.'
        if (n < 2) return n;
        return FibonacciRecursivo(n - 1) + FibonacciRecursivo(n - 2);
    }

    // Iterativa: solo guardo los dos últimos valores. Es la que entregaría.
    // Big O: tiempo O(n), espacio O(1).
    // Por qué: un ciclo de n vueltas con dos variables.
    public static long FibonacciIterativo(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        if (n < 2) return n;

        long anterior = 0, actual = 1;
        for (var i = 2; i <= n; i++)
        {
            (anterior, actual) = (actual, anterior + actual);
        }
        return actual;
    }

    // Con memo (programación dinámica de arriba hacia abajo): la recursiva, guardando lo ya calculado.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: cada F(i) se calcula una sola vez y queda en el diccionario; la pila sigue llegando a n.
    public static long FibonacciMemo(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        return FibonacciMemo(n, new Dictionary<int, long>());
    }

    private static long FibonacciMemo(int n, Dictionary<int, long> memo)
    {
        if (n < 2) return n;
        if (memo.TryGetValue(n, out var guardado)) return guardado;

        var resultado = FibonacciMemo(n - 1, memo) + FibonacciMemo(n - 2, memo);
        memo[n] = resultado;
        return resultado;
    }

    // Variante: "imprime los primeros N números de Fibonacci". Tiempo O(n), espacio O(n) por la lista.
    public static List<long> SerieFibonacci(int cantidad)
    {
        var serie = new List<long>();
        long anterior = 0, actual = 1;
        for (var i = 0; i < cantidad; i++)
        {
            serie.Add(anterior);
            (anterior, actual) = (actual, anterior + actual);
        }
        return serie;
    }
}
