// PARA USAR ESTE ARCHIVO
// Qué hace: katas de arreglos: Two Sum (fuerza bruta y con Dictionary), duplicados y segundo más grande.
// Dónde va: cualquier proyecto; no usa paquetes externos.
// Depende de: nada.
// Registrar: nada; es una clase estática. Uso: Arreglos.TwoSum([2, 7, 11, 15], 9).
// VA CONECTADO CON: Program.cs (demo) y tests/Algoritmos.Tests/ArreglosTests.cs.

namespace Algoritmos;

public static class Arreglos
{
    // ===================== KATA: Two Sum =====================
    // Enunciado: "Dado un arreglo de enteros y un número objetivo, devuelve los índices de los dos
    //            números que suman el objetivo. [2, 7, 11, 15] con objetivo 9 -> [0, 1]."
    // Decisión: no se puede usar el mismo elemento dos veces; si no hay solución devuelvo [] (vacío).

    // Versión 1, fuerza bruta: pruebo todas las parejas.
    // Big O: tiempo O(n²), espacio O(1).
    // Por qué: dos ciclos anidados y nada de memoria extra.
    public static int[] TwoSumFuerzaBruta(int[]? numeros, int objetivo)
    {
        if (numeros is null) return [];

        for (var i = 0; i < numeros.Length; i++)
        {
            // OJO: j empieza en i + 1 para no sumar un elemento consigo mismo.
            for (var j = i + 1; j < numeros.Length; j++)
            {
                if (numeros[i] + numeros[j] == objetivo) return [i, j];
            }
        }
        return [];
    }

    // Versión 2, con Dictionary: por cada número busco su complemento (objetivo - número) entre los ya vistos.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: un solo recorrido y buscar en un Dictionary es O(1) promedio. Cambio memoria por velocidad.
    public static int[] TwoSum(int[]? numeros, int objetivo)
    {
        if (numeros is null) return [];

        var vistos = new Dictionary<int, int>();   // valor -> índice donde lo vi
        for (var i = 0; i < numeros.Length; i++)
        {
            var complemento = objetivo - numeros[i];
            if (vistos.TryGetValue(complemento, out var indice)) return [indice, i];

            // OJO: guardo DESPUÉS de buscar. Así [3] con objetivo 6 no se empareja consigo mismo
            //      y [3, 3] con objetivo 6 sí devuelve [0, 1].
            vistos[numeros[i]] = i;
        }
        return [];
    }

    // ===================== KATA: Duplicados =====================
    // Enunciado: "Di si un arreglo tiene números repetidos" y luego "devuelve cuáles se repiten".
    // Solución: HashSet. Add devuelve false si el número ya estaba: ahí está el duplicado.
    // Big O: tiempo O(n), espacio O(n).
    // Por qué: un recorrido; Add y Contains en HashSet son O(1) promedio.
    // Alternativas: dos ciclos anidados -> O(n²) sin memoria extra; ordenar y comparar vecinos -> O(n log n).
    //   En una línea con LINQ: numeros.Length != numeros.Distinct().Count()
    public static bool TieneDuplicados(int[]? numeros)
    {
        if (numeros is null) return false;

        var vistos = new HashSet<int>();
        foreach (var n in numeros)
        {
            if (!vistos.Add(n)) return true;   // sale apenas encuentra el primero
        }
        return false;
    }

    // Cada número repetido una sola vez, en el orden en que se detectó: [1, 2, 3, 2, 1, 2] -> [2, 1].
    public static List<int> ObtenerDuplicados(int[]? numeros)
    {
        var resultado = new List<int>();
        if (numeros is null) return resultado;

        var vistos = new HashSet<int>();
        var yaReportados = new HashSet<int>();
        foreach (var n in numeros)
        {
            // OJO: yaReportados evita que un número que sale 3 veces aparezca 2 veces en el resultado.
            if (!vistos.Add(n) && yaReportados.Add(n)) resultado.Add(n);
        }
        return resultado;
    }

    // ===================== KATA: Segundo número más grande =====================
    // Enunciado: "Devuelve el segundo número más grande de un arreglo sin ordenarlo."
    // Decisión: segundo DISTINTO: [9, 9, 8] -> 8. Si no existe (vacío, un elemento, todos iguales) -> null.
    // Solución: un recorrido guardando el mayor y el segundo; cuando aparece un nuevo mayor, el viejo baja a segundo.
    // Big O: tiempo O(n), espacio O(1).
    // Por qué: un solo recorrido con dos variables.
    // Alternativa: ordenar y tomar el primero distinto del mayor -> O(n log n).
    //   LINQ: numeros.Distinct().OrderByDescending(x => x).Skip(1).FirstOrDefault()  (devuelve 0 si no hay: ambiguo).
    // OJO: no arranques con 0 ni con int.MinValue como "vacío": fallan con [-5, -3] o con int.MinValue en
    //      el arreglo. Por eso uso int? (null = todavía no hay valor).
    public static int? SegundoMasGrande(int[]? numeros)
    {
        if (numeros is null) return null;

        int? mayor = null;
        int? segundo = null;
        foreach (var n in numeros)
        {
            if (mayor is null || n > mayor)
            {
                segundo = mayor;
                mayor = n;
            }
            else if (n < mayor && (segundo is null || n > segundo))
            {
                segundo = n;
            }
        }
        return segundo;
    }
}
