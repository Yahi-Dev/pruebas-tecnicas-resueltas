// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas de las katas de Cadenas con casos borde (null, vacío, un carácter, mayúsculas, tildes).
// Dónde va: tests/Algoritmos.Tests/
// Depende de: xUnit y el proyecto Algoritmos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Algoritmos/Cadenas.cs.
// CAMBIA AQUÍ: si el evaluador te da un caso nuevo, agrégalo como otro [InlineData(...)].

namespace Algoritmos.Tests;

public class CadenasTests
{
    [Theory]
    [InlineData("Anita lava la tina", true)]
    [InlineData("Dábale arroz a la zorra el abad", true)]   // tildes
    [InlineData("ANITA lava LA tina", true)]                // mayúsculas
    [InlineData("¿Acaso hubo búhos acá?", true)]            // signos y tildes
    [InlineData("A man, a plan, a canal: Panama", true)]
    [InlineData("a", true)]                                 // un carácter
    [InlineData("", true)]                                  // vacío: se lee igual al revés
    [InlineData("ab", false)]
    [InlineData("Hola mundo", false)]
    [InlineData(null, false)]
    public void EsPalindromo_VariosTextos_DevuelveLoEsperado(string? texto, bool esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.EsPalindromo(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("Roma", "amor", true)]
    [InlineData("Listen", "Silent", true)]          // mayúsculas
    [InlineData("Ramón", "Norma", true)]            // tildes
    [InlineData("dormitory", "dirty room", true)]   // espacios
    [InlineData("hola", "holaa", false)]            // distinto largo
    [InlineData("aab", "abb", false)]               // mismas letras, distintas veces
    [InlineData("", "", true)]
    [InlineData(null, "amor", false)]
    [InlineData("Roma", null, false)]
    public void SonAnagramas_VariosPares_DevuelveLoEsperado(string? a, string? b, bool esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.SonAnagramas(a, b);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("hola", "aloh")]                    // largo par
    [InlineData("Ana", "anA")]                      // largo impar
    [InlineData("¡Hola, mundo!", "!odnum ,aloH¡")]
    [InlineData("a", "a")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Invertir_VariosTextos_DevuelveAlReves(string? texto, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.Invertir(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("Murciélago", 5)]   // tildes
    [InlineData("AEIOU", 5)]        // mayúsculas
    [InlineData("Pingüino", 4)]     // ü
    [InlineData("Hola Mundo", 4)]
    [InlineData("rhythm", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public void ContarVocales_VariosTextos_DevuelveLaCantidad(string? texto, int esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.ContarVocales(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("Hola mundo", 2)]
    [InlineData("  Hola   mundo  ", 2)]   // espacios de más
    [InlineData("uno\tdos\ntres", 3)]     // tab y salto de línea
    [InlineData("palabra", 1)]
    [InlineData("   ", 0)]
    [InlineData("", 0)]
    [InlineData(null, 0)]
    public void ContarPalabras_VariosTextos_DevuelveLaCantidad(string? texto, int esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.ContarPalabras(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void FrecuenciaDePalabras_TextoConRepetidas_CuentaSinImportarMayusculasNiSignos()
    {
        // Arrange
        var texto = "El banco y el cliente. ¡El banco!";

        // Act
        var frecuencia = Cadenas.FrecuenciaDePalabras(texto);

        // Assert
        Assert.Equal(4, frecuencia.Count);
        Assert.Equal(3, frecuencia["el"]);
        Assert.Equal(2, frecuencia["banco"]);
        Assert.Equal(1, frecuencia["cliente"]);
    }

    [Fact]
    public void FrecuenciaDePalabras_NullOSoloEspacios_DevuelveDiccionarioVacio()
    {
        // Arrange
        string? nulo = null;
        var soloEspacios = "   ";

        // Act
        var deNulo = Cadenas.FrecuenciaDePalabras(nulo);
        var deEspacios = Cadenas.FrecuenciaDePalabras(soloEspacios);

        // Assert
        Assert.Empty(deNulo);
        Assert.Empty(deEspacios);
    }

    [Theory]
    [InlineData("()", true)]
    [InlineData("{[()()]}", true)]
    [InlineData("a(b)c[d]{e}", true)]   // ignora lo que no es símbolo
    [InlineData("", true)]
    [InlineData("(]", false)]
    [InlineData("([)]", false)]         // cruzados
    [InlineData("((", false)]           // sobran aperturas
    [InlineData("())", false)]          // cierre sin apertura
    [InlineData(")(", false)]
    [InlineData(null, false)]
    public void EstaBalanceado_VariosTextos_DevuelveLoEsperado(string? texto, bool esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.EstaBalanceado(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("aaabb", "a3b2")]
    [InlineData("abc", "a1b1c1")]               // sueltos: cada letra lleva su 1
    [InlineData("a", "a1")]                     // un carácter
    [InlineData("aaAA", "a2A2")]                // distingue mayúsculas
    [InlineData("aabcccccaaa", "a2b1c5a3")]     // la misma letra en dos tramos
    [InlineData("aaaaaaaaaaaa", "a12")]         // conteo de dos dígitos
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Comprimir_VariosTextos_DevuelveLetraYConteo(string? texto, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.Comprimir(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("aaabb", "a3b2")]               // más corto: devuelve el comprimido
    [InlineData("abc", "abc")]                  // "a1b1c1" es más largo: devuelve el original
    [InlineData("aabb", "aabb")]                // empate: devuelve el original
    [InlineData("aabcccccaaa", "a2b1c5a3")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void ComprimirSiEsMasCorto_VariosTextos_SoloComprimeSiAhorra(string? texto, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Cadenas.ComprimirSiEsMasCorto(texto);

        // Assert
        Assert.Equal(esperado, resultado);
    }
}
