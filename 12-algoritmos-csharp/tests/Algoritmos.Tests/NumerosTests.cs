// PARA USAR ESTE ARCHIVO
// Qué hace: pruebas de FizzBuzz, número primo y Fibonacci (las tres versiones deben dar lo mismo).
// Dónde va: tests/Algoritmos.Tests/
// Depende de: xUnit y el proyecto Algoritmos (ProjectReference en el .csproj).
// VA CONECTADO CON: src/Algoritmos/Numeros.cs.

namespace Algoritmos.Tests;

public class NumerosTests
{
    [Theory]
    [InlineData(1, "1")]
    [InlineData(3, "Fizz")]
    [InlineData(5, "Buzz")]
    [InlineData(15, "FizzBuzz")]
    [InlineData(30, "FizzBuzz")]
    [InlineData(7, "7")]
    [InlineData(0, "FizzBuzz")]     // 0 es múltiplo de todo
    [InlineData(-3, "Fizz")]        // negativos
    [InlineData(-10, "Buzz")]
    public void FizzBuzz_VariosNumeros_DevuelveLaPalabraCorrecta(int numero, string esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Numeros.FizzBuzz(numero);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void FizzBuzzHasta_Quince_DevuelveLaSecuenciaCompleta()
    {
        // Arrange
        string[] esperado = ["1", "2", "Fizz", "4", "Buzz", "Fizz", "7", "8", "Fizz", "Buzz", "11", "Fizz", "13", "14", "FizzBuzz"];

        // Act
        var resultado = Numeros.FizzBuzzHasta(15);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void FizzBuzzHasta_CeroONegativo_DevuelveListaVacia(int n)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Numeros.FizzBuzzHasta(n);

        // Assert
        Assert.Empty(resultado);
    }

    [Theory]
    [InlineData(-7, false)]             // negativos no son primos
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]               // el único par primo
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(9, false)]              // impar pero no primo (3 x 3)
    [InlineData(17, true)]
    [InlineData(25, false)]             // cuadrado perfecto: prueba el <= de la raíz
    [InlineData(97, true)]
    [InlineData(7919, true)]
    [InlineData(int.MaxValue, true)]    // 2^31 - 1 es primo; prueba que i * i no se desborda
    public void EsPrimo_VariosNumeros_DevuelveLoEsperado(int n, bool esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var resultado = Numeros.EsPrimo(n);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData(0, 0L)]
    [InlineData(1, 1L)]
    [InlineData(2, 1L)]
    [InlineData(3, 2L)]
    [InlineData(10, 55L)]
    [InlineData(20, 6765L)]
    public void Fibonacci_TresVersiones_DevuelvenElMismoValor(int n, long esperado)
    {
        // Arrange: casos en InlineData

        // Act
        var recursivo = Numeros.FibonacciRecursivo(n);
        var iterativo = Numeros.FibonacciIterativo(n);
        var conMemo = Numeros.FibonacciMemo(n);

        // Assert
        Assert.Equal(esperado, recursivo);
        Assert.Equal(esperado, iterativo);
        Assert.Equal(esperado, conMemo);
    }

    [Fact]
    public void Fibonacci_NGrande_IterativoYMemoRespondenAlInstante()
    {
        // Arrange
        const long f50 = 12_586_269_025L;
        const long f92 = 7_540_113_804_746_346_429L;   // el último que cabe en long

        // Act
        var memo50 = Numeros.FibonacciMemo(50);       // el recursivo tardaría minutos
        var iterativo92 = Numeros.FibonacciIterativo(92);
        var memo92 = Numeros.FibonacciMemo(92);

        // Assert
        Assert.Equal(f50, memo50);
        Assert.Equal(f92, iterativo92);
        Assert.Equal(f92, memo92);
    }

    [Fact]
    public void Fibonacci_NNegativo_LanzaArgumentOutOfRangeException()
    {
        // Arrange
        const int negativo = -1;

        // Act + Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => Numeros.FibonacciRecursivo(negativo));
        Assert.Throws<ArgumentOutOfRangeException>(() => Numeros.FibonacciIterativo(negativo));
        Assert.Throws<ArgumentOutOfRangeException>(() => Numeros.FibonacciMemo(negativo));
    }

    [Fact]
    public void SerieFibonacci_Diez_DevuelveLosPrimerosDiez()
    {
        // Arrange
        long[] esperado = [0, 1, 1, 2, 3, 5, 8, 13, 21, 34];

        // Act
        var resultado = Numeros.SerieFibonacci(10);

        // Assert
        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void SerieFibonacci_Cero_DevuelveListaVacia()
    {
        // Arrange
        const int cantidad = 0;

        // Act
        var resultado = Numeros.SerieFibonacci(cantidad);

        // Assert
        Assert.Empty(resultado);
    }
}
