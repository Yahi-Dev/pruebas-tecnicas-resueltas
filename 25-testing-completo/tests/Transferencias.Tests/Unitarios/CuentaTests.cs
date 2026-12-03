// PARA USAR ESTE ARCHIVO
// Qué hace: tests de la entidad Cuenta sin mocks: la lógica propia y simple se prueba directo, creando el objeto con new.
// Dónde va: proyecto de tests, Unitarios/

using FluentAssertions;
using Transferencias.Tests.Ayudas;

namespace Transferencias.Tests.Unitarios;

public class CuentaTests
{
    [Fact]
    public void Debitar_MontoMenorAlSaldo_RestaDelSaldo()
    {
        // Arrange
        var cuenta = new CuentaBuilder().ConSaldo(1_000m).Construir();

        // Act
        cuenta.Debitar(250.75m);

        // Assert
        cuenta.Saldo.Should().Be(749.25m);
    }

    [Fact]
    public void Debitar_MontoMayorAlSaldo_LanzaInvalidOperationExceptionYNoCambiaElSaldo()
    {
        // Arrange
        var cuenta = new CuentaBuilder().ConNumero("1234567890").ConSaldo(100m).Construir();

        // Act
        var accion = () => cuenta.Debitar(100.01m);

        // Assert
        accion.Should().Throw<InvalidOperationException>().WithMessage("Saldo insuficiente en la cuenta 1234567890.");
        cuenta.Saldo.Should().Be(100m);
    }

    [Fact]
    public void Acreditar_MontoValido_SumaAlSaldo()
    {
        // Arrange
        var cuenta = new CuentaBuilder().ConSaldo(0.10m).Construir();

        // Act
        cuenta.Acreditar(0.20m);

        // Assert
        cuenta.Saldo.Should().Be(0.30m);   // con decimal da exacto; con double sería 0.30000000000000004
    }

    // Con int sí se puede usar [InlineData]: el int pasa solo a decimal al llamar a Acreditar.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5000)]
    public void Acreditar_MontoCeroONegativo_LanzaArgumentOutOfRangeException(int monto)
    {
        // Arrange
        var cuenta = new CuentaBuilder().ConSaldo(500m).Construir();

        // Act
        var accion = () => cuenta.Acreditar(monto);

        // Assert
        accion.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("monto");
        cuenta.Saldo.Should().Be(500m);
    }
}
