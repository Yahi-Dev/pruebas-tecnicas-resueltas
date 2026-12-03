// PARA USAR ESTE ARCHIVO
// Qué hace: tests de las reglas de Cuenta. Sin base, sin DI y sin mocks: el dominio no depende de nada, así que se
//           prueba creando objetos y llamando métodos. Son los tests más rápidos y los que más valen.

using Cuentas.Domain.Comun;
using Cuentas.Domain.Cuentas;
using FluentAssertions;

namespace Cuentas.Tests.Dominio;

public class CuentaTests
{
    private static readonly DateTime Hoy = new(2026, 12, 3, 14, 0, 0, DateTimeKind.Utc);

    private static Cuenta CuentaDeCarmen() => Cuenta.Abrir("1000000003", "Carmen Peña", TipoCuenta.Ahorro, 1_200m, Hoy);

    [Fact]
    public void Abrir_DepositoSuficiente_DejaElSaldoYElMovimientoDeApertura()
    {
        // Act
        var cuenta = Cuenta.Abrir("1000000009", "  Pedro Almonte ", TipoCuenta.Corriente, 1_500m, Hoy);

        // Assert
        cuenta.Saldo.Should().Be(1_500m);
        cuenta.Titular.Should().Be("Pedro Almonte");
        cuenta.FechaApertura.Should().Be(Hoy);
        cuenta.Movimientos.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Tipo = TipoMovimiento.Deposito,
            Monto = 1_500m,
            SaldoDespues = 1_500m,
            Descripcion = "Depósito de apertura"
        });
    }

    [Theory]
    [InlineData(TipoCuenta.Ahorro, 499.99, "Una cuenta Ahorro se abre con al menos 500.00.")]
    [InlineData(TipoCuenta.Corriente, 999.99, "Una cuenta Corriente se abre con al menos 1,000.00.")]
    public void Abrir_DepositoBajoElMinimo_LanzaReglaDeNegocio(TipoCuenta tipo, double deposito, string mensaje)
    {
        // Act
        var abrir = () => Cuenta.Abrir("1000000009", "Pedro Almonte", tipo, (decimal)deposito, Hoy);

        // Assert
        abrir.Should().Throw<ReglaDeNegocioException>().WithMessage(mensaje);
    }

    [Fact]
    public void Depositar_CuentaConSaldo_SumaYGuardaElSaldoDespues()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var movimiento = cuenta.Depositar(800m, Hoy.AddHours(1), "Depósito en ventanilla");

        // Assert
        cuenta.Saldo.Should().Be(2_000m);
        movimiento.SaldoDespues.Should().Be(2_000m);
        movimiento.Fecha.Should().Be(Hoy.AddHours(1));
        cuenta.Movimientos.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Depositar_MontoCeroONegativo_LanzaReglaDeNegocio(int monto)
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var depositar = () => cuenta.Depositar(monto, Hoy);

        // Assert
        depositar.Should().Throw<ReglaDeNegocioException>().WithMessage("El monto tiene que ser mayor que cero.");
        cuenta.Saldo.Should().Be(1_200m);
    }

    [Fact]
    public void Retirar_MasQueElSaldo_LanzaReglaDeNegocioYNoCambiaNada()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var retirar = () => cuenta.Retirar(5_000m, Hoy);

        // Assert
        retirar.Should().Throw<ReglaDeNegocioException>()
            .WithMessage("Saldo insuficiente en la cuenta 1000000003. Disponible: 1,200.00, solicitado: 5,000.00.");
        cuenta.Saldo.Should().Be(1_200m);
        cuenta.Movimientos.Should().ContainSingle("solo está el depósito de apertura");
    }

    [Fact]
    public void Retirar_TodoElSaldo_DejaLaCuentaEnCero()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        cuenta.Retirar(1_200m, Hoy);

        // Assert
        cuenta.Saldo.Should().Be(0m);
        cuenta.Movimientos.Last().Tipo.Should().Be(TipoMovimiento.Retiro);
    }
}
