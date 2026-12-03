// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el "después" de L. Las MISMAS pruebas corren contra cada cuenta que permite retiro:
//           si todas pasan, cualquiera se puede usar donde se pide un ICuentaConRetiro sin sorpresas.
// Dónde va: tests/<TuProyecto>.Tests/
// Depende de: xunit, FluentAssertions y el proyecto Solid (Solid.L.Despues).
// VA CONECTADO CON: src/Solid/L_SustitucionLiskov/Despues.cs (el contrato está comentado en ICuentaConRetiro).

using FluentAssertions;
using Solid.L.Despues;

namespace Solid.Tests;

public class L_SustitucionLiskovTests
{
    // CAMBIA AQUÍ: si agregas otra cuenta con retiro, súmala aquí y en los InlineData; debe pasar las mismas pruebas.
    private static readonly Dictionary<string, Func<ICuentaConRetiro>> Cuentas = new()
    {
        ["Ahorro"] = () => new CuentaAhorro("AH-001", 1_000m),
        ["Corriente"] = () => new CuentaCorriente("CC-001", 1_000m, limiteSobregiro: 500m),
    };

    [Theory]
    [InlineData("Ahorro")]
    [InlineData("Corriente")]
    public void Retirar_MontoDisponible_BajaElSaldoExactamenteEnElMonto(string tipo)
    {
        // Arrange
        var cuenta = Cuentas[tipo]();

        // Act
        cuenta.Retirar(300m);

        // Assert
        cuenta.Saldo.Should().Be(700m);
    }

    [Theory]
    [InlineData("Ahorro")]
    [InlineData("Corriente")]
    public void Retirar_MontoMayorAlDisponible_LanzaInvalidOperationYNoCambiaElSaldo(string tipo)
    {
        // Arrange
        var cuenta = Cuentas[tipo]();

        // Act
        var accion = () => cuenta.Retirar(1_000_000m);

        // Assert
        accion.Should().Throw<InvalidOperationException>().WithMessage("Fondos insuficientes*");
        cuenta.Saldo.Should().Be(1_000m);
    }

    [Theory]
    [InlineData("Ahorro", 0)]
    [InlineData("Corriente", -50)]
    public void Retirar_MontoCeroONegativo_LanzaArgumentOutOfRange(string tipo, decimal monto)
    {
        // Arrange
        var cuenta = Cuentas[tipo]();

        // Act
        var accion = () => cuenta.Retirar(monto);

        // Assert
        accion.Should().Throw<ArgumentOutOfRangeException>();
        cuenta.Saldo.Should().Be(1_000m);
    }

    [Fact]
    public void CobrarComision_CuentasDeDistintosTipos_CobraATodasSinPreguntarElTipo()
    {
        // Arrange
        var cuentas = Cuentas.Values.Select(crear => crear()).ToList();

        // Act
        new CobroComisionService().CobrarComision(cuentas, 50m);

        // Assert
        cuentas.Should().OnlyContain(c => c.Saldo == 950m);
    }

    [Fact]
    public void CuentaPlazoFijo_NoPermiteRetiros_NoImplementaICuentaConRetiro()
    {
        // Assert: el diseño impide pedirle un retiro; antes compilaba y lanzaba NotSupportedException.
        typeof(CuentaPlazoFijo).Should().NotImplement<ICuentaConRetiro>();
        typeof(CuentaPlazoFijo).Should().BeDerivedFrom<Cuenta>();
    }
}
