// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas de la búsqueda binaria (primero, último, no está, vacío, un elemento, negativos).
// Dónde va: tests/Algoritmos.Tests/
// Depende de: xUnit y el proyecto Algoritmos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Algoritmos/Busqueda.cs.

namespace Algoritmos.Tests;

public class BusquedaTests
{
    [Theory]
    [InlineData(new[] { 1, 3, 5, 7, 9, 11 }, 7, 3)]
    [InlineData(new[] { 1, 3, 5, 7, 9, 11 }, 1, 0)]       // primero
    [InlineData(new[] { 1, 3, 5, 7, 9, 11 }, 11, 5)]      // último
    [InlineData(new[] { 1, 3, 5, 7, 9, 11 }, 4, -1)]      // no está (cae entre dos)
    [InlineData(new[] { 1, 3, 5, 7, 9, 11 }, 100, -1)]    // mayor que todos
    [InlineData(new[] { -10, -5, 0, 5 }, -5, 1)]          // negativos
    [InlineData(new[] { 42 }, 42, 0)]                     // un elemento, está
    [InlineData(new[] { 42 }, 7, -1)]                     // un elemento, no está
    [InlineData(new int[0], 7, -1)]                       // vacío
    public void BusquedaBinaria_VariosCasos_DevuelveLaPosicionOMenosUno(int[] ordenado, int buscado, int esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Busqueda.BusquedaBinaria(ordenado, buscado);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void BusquedaBinaria_CadaElemento_EncuentraSuPosicion()
    {
        // Arrange
        var ordenado = Enumerable.Range(0, 100).Select(i => i * 3 - 50).ToArray();   // -50, -47, ..., 247

        // Act + Assert
        for (var i = 0; i < ordenado.Length; i++)
        {
            Assert.Equal(i, Busqueda.BusquedaBinaria(ordenado, ordenado[i]));
        }
    }

    [Fact]
    public void BusquedaBinaria_ArregloNull_DevuelveMenosUno()
    {
        // Arrange
        int[]? ordenado = null;

        // Act
        var resultado = Busqueda.BusquedaBinaria(ordenado, 5);

        // Assert
        Assert.Equal(-1, resultado);
    }
}
