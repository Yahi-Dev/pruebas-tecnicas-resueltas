# 12 - Algoritmos en C# (katas de entrevista)

## Enunciado
> Resuelve en C#, sin LINQ ni métodos que hagan el trabajo (`Reverse`, `Sort`), las katas típicas de entrevista y di la complejidad Big O de cada una: FizzBuzz, palíndromo, anagramas, invertir un string, contar vocales y palabras, Two Sum, paréntesis balanceados, duplicados, segundo número más grande, número primo, Fibonacci (iterativo y recursivo), compresión de strings ("aaabb" → "a3b2"), ordenamiento burbuja y búsqueda binaria. Con tests.

Consola que muestra cada kata con su entrada y salida, y 146 tests (xUnit + FluentAssertions) con los casos borde: `null`, vacío, un elemento, negativos, empates y tildes.

## Copiar y pegar en 4 pasos
1. Busca la kata en la tabla de abajo y abre su archivo. Cada una trae el enunciado, la solución explicada, el Big O con el porqué y la alternativa.
2. Copia el método. Si usa un ayudante (por ejemplo `EsPalindromo` usa `Normalizar`), el comentario `VA CONECTADO CON` lo dice: cópialos juntos.
3. Antes de escribir, di en voz alta los casos borde y qué decides con cada uno (`null`, vacío, mayúsculas, tildes). El comentario `OJO` de cada kata los trae.
4. Termina diciendo el Big O de tiempo y de espacio, y qué cambiarías si el evaluador pide otra cosa (la "Alternativa" de cada kata).

| Kata | Método | Archivo | Tiempo | Espacio | Idea clave |
|---|---|---|---|---|---|
| FizzBuzz | `Numeros.FizzBuzz`, `FizzBuzzHasta` | [Numeros.cs](src/Algoritmos/Numeros.cs) | O(n) | O(n) | Preguntar primero por 15 (o por `% 3 == 0 && % 5 == 0`). |
| Palíndromo | `Cadenas.EsPalindromo` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(n) | Limpiar (minúsculas, sin tildes ni espacios) y comparar con dos punteros. |
| Anagramas | `Cadenas.SonAnagramas` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(k) | Contar letras con un `Dictionary`: +1 con la primera, -1 con la segunda. |
| Invertir sin `Reverse` | `Cadenas.Invertir` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(n) | `char[]` e intercambiar extremos; nunca `+=` en un ciclo. |
| Contar vocales | `Cadenas.ContarVocales` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(1) | Recorrer y preguntar contra un conjunto de vocales (con y sin tilde). |
| Contar palabras | `Cadenas.ContarPalabras`, `FrecuenciaDePalabras` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(1) / O(p) | Contar cada inicio de palabra (algo que no es espacio después de un espacio); frecuencia con `Dictionary`. |
| Two Sum | `Arreglos.TwoSum` (y `TwoSumFuerzaBruta`) | [Arreglos.cs](src/Algoritmos/Arreglos.cs) | O(n) | O(n) | Guardar valor → índice y buscar `objetivo - actual` antes de agregar. |
| Paréntesis balanceados | `Cadenas.EstaBalanceado` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(n) | Pila: abre → push; cierra → pop y comparar; al final la pila vacía. |
| Duplicados | `Arreglos.TieneDuplicados`, `ObtenerDuplicados` | [Arreglos.cs](src/Algoritmos/Arreglos.cs) | O(n) | O(n) | `HashSet.Add` devuelve `false` si ya estaba. |
| Segundo más grande | `Arreglos.SegundoMasGrande` | [Arreglos.cs](src/Algoritmos/Arreglos.cs) | O(n) | O(1) | Un recorrido con dos variables; con `[4, 4]` no hay segundo distinto (`null`). |
| Número primo | `Numeros.EsPrimo` | [Numeros.cs](src/Algoritmos/Numeros.cs) | O(√n) | O(1) | Probar divisores impares hasta la raíz; 0, 1 y negativos no son primos. |
| Fibonacci | `FibonacciIterativo`, `FibonacciRecursivo`, `FibonacciMemo` | [Numeros.cs](src/Algoritmos/Numeros.cs) | O(n) / O(2^n) / O(n) | O(1) / O(n) / O(n) | Entregar el iterativo; el recursivo es para mostrar por qué no. |
| Compresión | `Cadenas.Comprimir`, `ComprimirSiEsMasCorto` | [Cadenas.cs](src/Algoritmos/Cadenas.cs) | O(n) | O(n) | Contar repeticiones seguidas y escribir letra + número con `StringBuilder`. |
| Burbuja | `Ordenamiento.Burbuja` | [Ordenamiento.cs](src/Algoritmos/Ordenamiento.cs) | O(n²), O(n) si ya está ordenado | O(1) | Comparar vecinos e intercambiar; salir si una pasada no cambió nada. |
| Búsqueda binaria | `Busqueda.BusquedaBinaria` | [Busqueda.cs](src/Algoritmos/Busqueda.cs) | O(log n) | O(1) | Solo con arreglo ordenado; `while (inicio <= fin)` y `medio = inicio + (fin - inicio) / 2`. |

### Big O en 30 segundos
| Notación | Nombre | Ejemplo de aquí | Con n = 1,000,000 |
|---|---|---|---|
| O(1) | Constante | Buscar en `Dictionary` / `HashSet` | 1 paso |
| O(log n) | Logarítmica | Búsqueda binaria | ~20 pasos |
| O(√n) | Raíz | Número primo | ~1,000 pasos |
| O(n) | Lineal | Two Sum con `Dictionary`, palíndromo | 1 millón |
| O(n log n) | Lineal-logarítmica | `Array.Sort`, ordenar y comparar anagramas | ~20 millones |
| O(n²) | Cuadrática | Burbuja, Two Sum con dos ciclos | 1 billón: no termina |
| O(2^n) | Exponencial | Fibonacci recursivo | Ni con n = 60 |

Reglas para decirlo: un ciclo es O(n); un ciclo dentro de otro, O(n²); partir el problema a la mitad en cada paso, O(log n). Se quitan constantes (O(2n) es O(n)) y se queda el término mayor. El espacio cuenta solo la memoria extra que creas (diccionarios, copias, la pila de la recursión).

## Archivos clave
| Archivo | Para qué sirve | Qué tocar si lo reutilizo |
|---|---|---|
| [src/Algoritmos/Cadenas.cs](src/Algoritmos/Cadenas.cs) | Palíndromo, anagramas, invertir, vocales, palabras, paréntesis y compresión, y el ayudante `Normalizar` (quita tildes). | Las decisiones de cada kata (¿distingue mayúsculas?, ¿cuenta la "y"?). |
| [src/Algoritmos/Arreglos.cs](src/Algoritmos/Arreglos.cs) | Two Sum (dos versiones), duplicados y segundo más grande. | Qué devolver si no hay solución (`[]`, `null`, excepción). |
| [src/Algoritmos/Numeros.cs](src/Algoritmos/Numeros.cs) | FizzBuzz, primo y Fibonacci de tres formas. | Textos de FizzBuzz. |
| [src/Algoritmos/Ordenamiento.cs](src/Algoritmos/Ordenamiento.cs) | Burbuja con salida temprana. | Orden descendente: cambiar `>` por `<`. |
| [src/Algoritmos/Busqueda.cs](src/Algoritmos/Busqueda.cs) | Búsqueda binaria iterativa. | Nada. |
| [src/Algoritmos/Program.cs](src/Algoritmos/Program.cs) | Demo de todas las katas en la consola. | Agregar la demo de una kata nueva. |
| [tests/Algoritmos.Tests/](tests/Algoritmos.Tests/) | 146 casos con `[Theory]` + `[InlineData]`, incluidos los bordes. | Tus casos. |

## Si da error
| Error | Causa | Solución |
|---|---|---|
| `IndexOutOfRangeException: Index was outside the bounds of the array.` | El ciclo llega a `Length` (`i <= arr.Length`) o se lee `arr[i + 1]` en la última vuelta. | `i < arr.Length`; en comparaciones con el vecino, `i < arr.Length - 1`. |
| `InvalidOperationException: Stack empty.` | `Pop()` con la pila vacía (un cierre sin apertura, como en `")("`). | Preguntar `pila.Count == 0` antes del `Pop`. |
| El proceso muere con `Stack overflow.` | Recursión sin caso base (o con un caso base que nunca se alcanza). | `if (n < 2) return n;` antes de la llamada recursiva. |
| Fibonacci recursivo con 50 no termina | Es O(2^n). | Iterativo o con memo. |
| Fibonacci da negativo pasando de F(92) | `long` se desborda en silencio. | `checked { ... }` para que lance `OverflowException`, o `System.Numerics.BigInteger`. |
| `ArgumentException: An item with the same key has already been added.` | `dict.Add` con una clave repetida. | `dict[clave] = valor`, `TryAdd` o `TryGetValue` antes. |
| La búsqueda binaria devuelve -1 con un valor que sí está | El arreglo no está ordenado, o el ciclo usa `<` en vez de `<=`. | Ordenar antes y usar `while (inicio <= fin)`. |
| "Dábale arroz a la zorra el abad" no sale palíndromo | Las tildes y los espacios cuentan como caracteres distintos. | Normalizar: `Normalize(NormalizationForm.FormD)` y quitar `NonSpacingMark`, minúsculas, solo letras y dígitos. |
| `NullReferenceException` | La kata recibió `null`. | Decidir el valor neutro (`false`, `0`, `""`) o `ArgumentNullException.ThrowIfNull(texto)`. |
| Tildes como `DÃ¡bale` en la consola | La consola de Windows no está en UTF-8. | `Console.OutputEncoding = System.Text.Encoding.UTF8;` |

## Cómo lo explico al evaluador
- Primero repito el problema con mis palabras y digo los casos borde (`null`, vacío, un elemento, repetidos, tildes) y qué decido con cada uno.
- Doy primero la solución directa y su Big O, y después la mejoro: Two Sum pasa de O(n²) con dos ciclos a O(n) con un `Dictionary`, cambiando memoria por velocidad.
- Elijo la estructura según la operación que necesito rápida: `HashSet` y `Dictionary` para buscar en O(1), una pila para emparejar aperturas y cierres, dos punteros para comparar extremos sin copiar.
- Cada kata tiene tests con `[Theory]` que cubren los bordes; en la prueba los escribo primero como ejemplos y después el código.

## Comandos
```bash
cd 12-algoritmos-csharp
dotnet run --project src/Algoritmos             # demo de todas las katas
dotnet test                                     # 146 tests
dotnet test --filter "FullyQualifiedName~CadenasTests"
dotnet test --filter "DisplayName~TwoSum"       # solo una kata
```
