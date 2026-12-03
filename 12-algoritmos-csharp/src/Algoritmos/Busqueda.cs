// PARA USAR ESTE ARCHIVO
// Qué hace: búsqueda binaria hecha a mano sobre un arreglo ORDENADO.
// Dónde va: cualquier proyecto; no usa paquetes externos.
// Depende de: nada.
// Registrar: nada; es una clase estática. Uso: Busqueda.BusquedaBinaria(ordenado, 7).
// VA CONECTADO CON: Program.cs (demo, la usa después de Ordenamiento.Burbuja) y tests/Algoritmos.Tests/BusquedaTests.cs.

namespace Algoritmos;

public static class Busqueda
{
    // ===================== KATA: Búsqueda binaria =====================
    // Enunciado: "Dado un arreglo ordenado, devuelve la posición de un número o -1 si no está.
    //            Sin usar Array.BinarySearch ni IndexOf."
    // Solución: miro el elemento del medio. Si es menor que el buscado, descarto la mitad izquierda;
    //           si es mayor, la derecha. Repito hasta encontrarlo o quedarme sin rango.
    // Big O: tiempo O(log n), espacio O(1).
    // Por qué: cada vuelta descarta la mitad: 1,000,000 de elementos se resuelven en unas 20 comparaciones.
    // Alternativa: búsqueda lineal -> O(n), pero sirve con arreglos desordenados.
    //   Versión recursiva -> mismo tiempo, pero espacio O(log n) por la pila de llamadas.
    // SIN ESTO NO FUNCIONA: el arreglo tiene que venir ordenado; si no, puede devolver -1 aunque el número esté.
    // OJO: con números repetidos devuelve la posición de uno de ellos, no necesariamente la primera.
    public static int BusquedaBinaria(int[]? ordenado, int buscado)
    {
        if (ordenado is null) return -1;

        var inicio = 0;
        var fin = ordenado.Length - 1;

        // OJO: es <= y no <. Con < no revisa el último candidato cuando inicio == fin.
        while (inicio <= fin)
        {
            // OJO: inicio + (fin - inicio) / 2 evita el overflow de (inicio + fin) / 2 con arreglos enormes.
            var medio = inicio + (fin - inicio) / 2;

            if (ordenado[medio] == buscado) return medio;

            if (ordenado[medio] < buscado)
                inicio = medio + 1;   // el buscado está a la derecha
            else
                fin = medio - 1;      // el buscado está a la izquierda
        }
        return -1;
    }
}
