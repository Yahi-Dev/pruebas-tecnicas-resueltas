// PARA USAR ESTE ARCHIVO
// Qué hace: ordenamiento burbuja hecho a mano (sin Array.Sort ni LINQ).
// Dónde va: cualquier proyecto; no usa paquetes externos.
// Depende de: nada.
// Registrar: nada; es una clase estática. Uso: Ordenamiento.Burbuja(arreglo); ordena el MISMO arreglo.
// VA CONECTADO CON: Program.cs (demo) y tests/Algoritmos.Tests/OrdenamientoTests.cs.

namespace Algoritmos;

public static class Ordenamiento
{
    // ===================== KATA: Ordenamiento burbuja =====================
    // Enunciado: "Ordena un arreglo de enteros de menor a mayor sin usar Sort()."
    // Solución: recorro comparando vecinos y los intercambio si están al revés. En cada pasada el mayor
    //           "burbujea" hasta el final, así que la siguiente pasada recorre uno menos.
    // Big O: tiempo O(n²) en el peor caso y en promedio, O(n) si ya viene ordenado; espacio O(1).
    // Por qué: dos ciclos anidados; ordena dentro del mismo arreglo. La bandera corta cuando no hubo cambios.
    // Alternativa: en código real, Array.Sort(arreglo) (introsort, O(n log n)).
    public static void Burbuja(int[]? numeros)
    {
        if (numeros is null) return;

        for (var i = 0; i < numeros.Length - 1; i++)
        {
            var huboIntercambio = false;

            // SIN ESTO NO FUNCIONA: el límite j < Length - 1 - i. Sin el -1, numeros[j + 1] se sale del
            // arreglo (IndexOutOfRangeException); el -i evita revisar otra vez lo que ya quedó al final.
            for (var j = 0; j < numeros.Length - 1 - i; j++)
            {
                // CAMBIA AQUÍ: usa < para ordenar de mayor a menor.
                if (numeros[j] > numeros[j + 1])
                {
                    (numeros[j], numeros[j + 1]) = (numeros[j + 1], numeros[j]);
                    huboIntercambio = true;
                }
            }

            // OJO: si en una pasada no hubo intercambios, ya está ordenado: salgo (mejor caso O(n)).
            if (!huboIntercambio) break;
        }
    }
}
