using FluentAssertions;
using Patrones.Builder;
using Patrones.Dominio;

namespace Patrones.Tests;

public class BuilderTests
{
    private static readonly Cuenta Luis = new() { Numero = "1000000002", Titular = "Luis Rodríguez", Tipo = TipoCuenta.Corriente };
    private static readonly DateOnly Primero = new(2026, 11, 1);
    private static readonly DateOnly Treinta = new(2026, 11, 30);

    private static EstadoDeCuentaBuilder NoviembreDeLuis() => new EstadoDeCuentaBuilder()
        .ParaCuenta(Luis)
        .DelPeriodo(Primero, Treinta)
        .ConSaldoInicial(25_000m)
        .ConMovimiento(new DateTime(2026, 11, 15), "Depósito de nómina", 18_000m)
        .ConMovimiento(new DateTime(2026, 11, 5), "Pago de tarjeta", -7_500m)
        .ConMovimiento(new DateTime(2026, 11, 20), "Transferencia recibida", 3_000m);

    [Fact]
    public void Construir_MovimientosDesordenados_LosOrdenaPorFechaYLlevaElBalance()
    {
        // Act
        var estado = NoviembreDeLuis().Construir();

        // Assert
        estado.Lineas.Select(l => l.Descripcion).Should().Equal("Pago de tarjeta", "Depósito de nómina", "Transferencia recibida");
        estado.Lineas.Select(l => l.Balance).Should().Equal(17_500m, 35_500m, 38_500m);
        estado.TotalCreditos.Should().Be(21_000m);
        estado.TotalDebitos.Should().Be(7_500m);
        estado.SaldoFinal.Should().Be(38_500m);
        estado.Titular.Should().Be("Luis Rodríguez");
    }

    [Fact]
    public void Construir_ConComision_LaPoneAlFinalYLaRestaDelSaldo()
    {
        // Act
        var estado = NoviembreDeLuis().ConComision(350m).Construir();

        // Assert
        var ultima = estado.Lineas[^1];
        ultima.Descripcion.Should().Be("Comisión por manejo de cuenta");
        ultima.Fecha.Should().Be(new DateTime(2026, 11, 30, 23, 59, 0));
        ultima.Debito.Should().Be(350m);
        estado.SaldoFinal.Should().Be(38_150m);
        estado.TotalDebitos.Should().Be(7_850m);
    }

    [Fact]
    public void Construir_SinCuenta_DiceQueFaltaYQueLlamar()
    {
        // Arrange
        var builder = new EstadoDeCuentaBuilder().DelPeriodo(Primero, Treinta);

        // Act
        var construir = () => builder.Construir();

        // Assert
        construir.Should().Throw<InvalidOperationException>()
            .WithMessage("Falta la cuenta: llama a ParaCuenta(...) antes de Construir().");
    }

    [Fact]
    public void Construir_MovimientoFueraDelPeriodo_LanzaErrorConElMovimiento()
    {
        // Arrange
        var builder = NoviembreDeLuis().ConMovimiento(new DateTime(2026, 12, 1), "Pago de luz", -2_300m);

        // Act
        var construir = () => builder.Construir();

        // Assert
        construir.Should().Throw<InvalidOperationException>()
            .WithMessage("El movimiento 'Pago de luz' del 2026-12-01 está fuera del período.");
    }

    [Fact]
    public void DelPeriodo_FinAntesDelInicio_LanzaArgumentException()
    {
        // Act
        var periodo = () => new EstadoDeCuentaBuilder().DelPeriodo(Treinta, Primero);

        // Assert
        periodo.Should().Throw<ArgumentException>().WithParameterName("hasta");
    }
}
