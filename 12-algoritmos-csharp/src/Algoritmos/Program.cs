// PARA USAR ESTE ARCHIVO
// Qué hace: demo en consola de todas las katas; imprime entrada -> salida de cada una.
// Dónde va: src/Algoritmos/Program.cs (top-level statements de .NET 8).
// Depende de: Cadenas.cs, Numeros.cs, Arreglos.cs, Ordenamiento.cs y Busqueda.cs.
// VA CONECTADO CON: cada archivo de katas; si agregas una kata, agrega aquí su demo.

using Algoritmos;

// OJO: sin UTF-8 la consola de Windows muestra mal las tildes y la ñ ("DÃ¡bale").
Console.OutputEncoding = System.Text.Encoding.UTF8;

Titulo("FizzBuzz del 1 al 15");
Console.WriteLine(string.Join(", ", Numeros.FizzBuzzHasta(15)));

Titulo("Palíndromo");
foreach (var texto in new[] { "Anita lava la tina", "Dábale arroz a la zorra el abad", "Hola mundo" })
    Console.WriteLine($"\"{texto}\" -> {Cadenas.EsPalindromo(texto)}");

Titulo("Anagramas");
Console.WriteLine($"Roma / amor -> {Cadenas.SonAnagramas("Roma", "amor")}");
Console.WriteLine($"Ramón / Norma -> {Cadenas.SonAnagramas("Ramón", "Norma")}");
Console.WriteLine($"hola / hala -> {Cadenas.SonAnagramas("hola", "hala")}");

Titulo("Invertir sin Reverse");
Console.WriteLine($"\"Superintendencia\" -> \"{Cadenas.Invertir("Superintendencia")}\"");

Titulo("Contar vocales y palabras");
const string frase = "  El murciélago   pagó su préstamo  ";
Console.WriteLine($"\"{frase}\" -> {Cadenas.ContarVocales(frase)} vocales, {Cadenas.ContarPalabras(frase)} palabras");
foreach (var (palabra, veces) in Cadenas.FrecuenciaDePalabras("El banco y el cliente. ¡El banco!"))
    Console.WriteLine($"  {palabra}: {veces}");

Titulo("Two Sum");
int[] numeros = [2, 7, 11, 15];
Console.WriteLine($"{Lista(numeros)} objetivo 9 -> fuerza bruta {Lista(Arreglos.TwoSumFuerzaBruta(numeros, 9))}, Dictionary {Lista(Arreglos.TwoSum(numeros, 9))}");

Titulo("Paréntesis balanceados");
foreach (var texto in new[] { "{[()()]}", "([)]", "((" })
    Console.WriteLine($"{texto} -> {Cadenas.EstaBalanceado(texto)}");

Titulo("Duplicados");
int[] conRepetidos = [1, 2, 3, 2, 1, 2];
Console.WriteLine($"{Lista(conRepetidos)} -> tiene: {Arreglos.TieneDuplicados(conRepetidos)}, cuáles: {Lista(Arreglos.ObtenerDuplicados(conRepetidos))}");

Titulo("Segundo número más grande");
Console.WriteLine($"[1, 5, 3, 9, 7] -> {Arreglos.SegundoMasGrande([1, 5, 3, 9, 7])}");
Console.WriteLine($"[4, 4] -> {Arreglos.SegundoMasGrande([4, 4])?.ToString() ?? "null (no hay segundo distinto)"}");

Titulo("Número primo (del 1 al 30)");
Console.WriteLine(string.Join(", ", Enumerable.Range(1, 30).Where(Numeros.EsPrimo)));

Titulo("Fibonacci");
Console.WriteLine($"Primeros 10: {string.Join(", ", Numeros.SerieFibonacci(10))}");
Console.WriteLine($"F(30) recursivo {Numeros.FibonacciRecursivo(30)} | iterativo {Numeros.FibonacciIterativo(30)} | memo {Numeros.FibonacciMemo(30)}");
Console.WriteLine($"F(90) iterativo {Numeros.FibonacciIterativo(90)} (el recursivo no terminaría)");

Titulo("Compresión");
foreach (var texto in new[] { "aaabb", "abc", "aabcccccaaa" })
    Console.WriteLine($"{texto} -> {Cadenas.Comprimir(texto)} | si es más corto: {Cadenas.ComprimirSiEsMasCorto(texto)}");

Titulo("Burbuja");
int[] desordenado = [5, -1, 4, 2, 8, 0];
Console.Write($"{Lista(desordenado)} -> ");
Ordenamiento.Burbuja(desordenado);
Console.WriteLine(Lista(desordenado));

Titulo("Búsqueda binaria (sobre el arreglo ya ordenado)");
Console.WriteLine($"Buscar 8 en {Lista(desordenado)} -> índice {Busqueda.BusquedaBinaria(desordenado, 8)}");
Console.WriteLine($"Buscar 3 -> {Busqueda.BusquedaBinaria(desordenado, 3)} (no está)");

static void Titulo(string texto) => Console.WriteLine($"\n== {texto} ==");

static string Lista(IEnumerable<int> valores) => $"[{string.Join(", ", valores)}]";
