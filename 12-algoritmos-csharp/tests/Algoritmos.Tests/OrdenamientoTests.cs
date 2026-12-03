// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas del ordenamiento burbuja (casos borde y comparación contra Array.Sort).
// Dónde va: tests/Algoritmos.Tests/
// Depende de: xUnit y el proyecto Algoritmos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Algoritmos/Ordenamiento.cs.

namespace Algoritmos.Tests;

public class OrdenamientoTests
{
    [Theory]
    [InlineData(new[] { 5, 1, 4, 2, 8 }, new[] { 1, 2, 4, 5, 8 })]
    [InlineData(new[] { 3, -1, 0, -10, 7 }, new[] { -10, -1, 0, 3, 7 })]   // negativos
    [InlineData(new[] { 3, 1, 3, 2, 1 }, new[] { 1, 1, 2, 3, 3 })]         // repetidos
    [InlineData(new[] { 1, 2, 3, 4 }, new[] { 1, 2, 3, 4 })]               // ya ordenado (mejor caso)
    [InlineData(new[] { 4, 3, 2, 1 }, new[] { 1, 2, 3, 4 })]               // al revés (peor caso)
    [InlineData(new[] { 42 }, new[] { 42 })]                               // un elemento
    [InlineData(new int[0], new int[0])]                                   // vacío
    public void Burbuja_VariosArreglos_QuedaOrdenadoDeMenorAMayor(int[] numeros, int[] esperado)
    {
        // Arrange
        // OJO: Burbuja modifica el arreglo; trabajo sobre una copia para no tocar el de InlineData.
        var copia = (int[])numeros.Clone();

        // Act
        Ordenamiento.Burbuja(copia);

        // Assert
        Assert.Equal(esperado, copia);
    }

    [Fact]
    public void Burbuja_ArregloAleatorio_QuedaIgualQueConArraySort()
    {
        // Arrange
        var aleatorio = new Random(2024);   // semilla fija: siempre los mismos números
        var numeros = Enumerable.Range(0, 200).Select(_ => aleatorio.Next(-1000, 1000)).ToArray();
        var esperado = (int[])numeros.Clone();
        Array.Sort(esperado);

        // Act
        Ordenamiento.Burbuja(numeros);

        // Assert
        Assert.Equal(esperado, numeros);
    }

    [Fact]
    public void Burbuja_ArregloNull_NoLanzaExcepcion()
    {
        // Arrange
        int[]? numeros = null;

        // Act
        var excepcion = Record.Exception(() => Ordenamiento.Burbuja(numeros));

        // Assert
        Assert.Null(excepcion);
    }
}
