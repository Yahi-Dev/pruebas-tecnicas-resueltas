// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas de Two Sum (las dos versiones), duplicados y segundo más grande, con casos borde.
// Dónde va: tests/Algoritmos.Tests/
// Depende de: xUnit y el proyecto Algoritmos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Algoritmos/Arreglos.cs.
// OJO: en InlineData los arreglos van como new[] { ... } y el vacío como new int[0] (los atributos no aceptan []).

namespace Algoritmos.Tests;

public class ArreglosTests
{
    [Theory]
    [InlineData(new[] { 2, 7, 11, 15 }, 9, new[] { 0, 1 })]
    [InlineData(new[] { 3, 2, 4 }, 6, new[] { 1, 2 })]
    [InlineData(new[] { 3, 3 }, 6, new[] { 0, 1 })]            // mismo valor en distinto índice
    [InlineData(new[] { -3, 4, 3, 90 }, 0, new[] { 0, 2 })]    // negativos
    [InlineData(new[] { 1, 2, 3 }, 100, new int[0])]           // sin solución
    [InlineData(new[] { 5 }, 10, new int[0])]                  // un elemento: no se usa dos veces
    [InlineData(new int[0], 5, new int[0])]                    // vacío
    public void TwoSum_AmbasVersiones_DevuelvenLosIndicesEsperados(int[] numeros, int objetivo, int[] esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var fuerzaBruta = Arreglos.TwoSumFuerzaBruta(numeros, objetivo);
        var conDiccionario = Arreglos.TwoSum(numeros, objetivo);

        // Assert
        Assert.Equal(esperado, fuerzaBruta);
        Assert.Equal(esperado, conDiccionario);
    }

    [Fact]
    public void TwoSum_ArregloNull_DevuelveVacio()
    {
        // Arrange
        int[]? numeros = null;

        // Act
        var fuerzaBruta = Arreglos.TwoSumFuerzaBruta(numeros, 9);
        var conDiccionario = Arreglos.TwoSum(numeros, 9);

        // Assert
        Assert.Empty(fuerzaBruta);
        Assert.Empty(conDiccionario);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 1 }, true)]
    [InlineData(new[] { -1, 5, -1 }, true)]     // negativos
    [InlineData(new[] { 1, 2, 3 }, false)]
    [InlineData(new[] { 7 }, false)]            // un elemento
    [InlineData(new int[0], false)]             // vacío
    public void TieneDuplicados_VariosArreglos_DevuelveLoEsperado(int[] numeros, bool esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Arreglos.TieneDuplicados(numeros);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 2, 1, 2 }, new[] { 2, 1 })]   // cada repetido una sola vez
    [InlineData(new[] { 5, 5, 5, 5 }, new[] { 5 })]
    [InlineData(new[] { -1, 0, -1 }, new[] { -1 })]            // negativos
    [InlineData(new[] { 1, 2, 3 }, new int[0])]                // sin repetidos
    [InlineData(new int[0], new int[0])]                       // vacío
    public void ObtenerDuplicados_VariosArreglos_DevuelveLosRepetidos(int[] numeros, int[] esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Arreglos.ObtenerDuplicados(numeros);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void Duplicados_ArregloNull_NoRevientan()
    {
        // Arrange
        int[]? numeros = null;

        // Act
        var tiene = Arreglos.TieneDuplicados(numeros);
        var cuales = Arreglos.ObtenerDuplicados(numeros);

        // Assert
        Assert.False(tiene);
        Assert.Empty(cuales);
    }

    [Theory]
    [InlineData(new[] { 1, 5, 3, 9, 7 }, 7)]
    [InlineData(new[] { 9, 9, 8 }, 8)]                   // segundo DISTINTO
    [InlineData(new[] { -1, -5, -3 }, -3)]               // todos negativos
    [InlineData(new[] { int.MinValue, 0 }, int.MinValue)]
    [InlineData(new[] { 5, 5, 5 }, null)]                // todos iguales: no hay segundo
    [InlineData(new[] { 42 }, null)]                     // un elemento
    [InlineData(new int[0], null)]                       // vacío
    public void SegundoMasGrande_VariosArreglos_DevuelveLoEsperado(int[] numeros, int? esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Arreglos.SegundoMasGrande(numeros);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void SegundoMasGrande_ArregloNull_DevuelveNull()
    {
        // Arrange
        int[]? numeros = null;

        // Act
        var resultado = Arreglos.SegundoMasGrande(numeros);

        // Assert
        Assert.Null(resultado);
    }
}
