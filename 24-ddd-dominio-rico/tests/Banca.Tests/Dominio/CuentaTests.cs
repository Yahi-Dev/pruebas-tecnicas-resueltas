// PARA USAR ESTE ARCHIVO
// Qué hace: tests de las invariantes de Cuenta y de los eventos que registra. Cada test parte de una cuenta sin
//           eventos pendientes, así solo ve los que produce lo que se prueba.

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using FluentAssertions;

namespace Banca.Tests.Dominio;

public class CuentaTests
{
    private static readonly DateTime Hoy = new(2026, 12, 3, 14, 0, 0, DateTimeKind.Utc);

    private static Dinero Pesos(decimal monto) => Dinero.De(monto, Moneda.DOP);

    private static Cuenta CuentaDeCarmen()
    {
        var cuenta = Cuenta.Abrir("1000000003", "Carmen Peña", Moneda.DOP, Hoy);
        cuenta.Depositar(Pesos(1_200m), Hoy, "Depósito inicial");
        cuenta.LimpiarEventos();
        return cuenta;
    }

    [Fact]
    public void Abrir_DatosValidos_EmpiezaActivaEnCeroYRegistraCuentaAbierta()
    {
        // Act
        var cuenta = Cuenta.Abrir("1000000009", "  Pedro Almonte ", Moneda.USD, Hoy);

        // Assert
        cuenta.Saldo.Should().Be(Dinero.Cero(Moneda.USD));
        cuenta.Titular.Should().Be("Pedro Almonte");
        cuenta.Estado.Should().Be(EstadoCuenta.Activa);
        cuenta.Movimientos.Should().BeEmpty();
        cuenta.Eventos.Should().ContainSingle()
            .Which.Should().Be(new CuentaAbierta("1000000009", "Pedro Almonte", Moneda.USD, Hoy));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Abrir_SinTitular_LanzaExcepcionDeDominio(string titular)
    {
        // Act
        var abrir = () => Cuenta.Abrir("1000000009", titular, Moneda.DOP, Hoy);

        // Assert
        abrir.Should().Throw<ExcepcionDeDominio>().WithMessage("El titular es obligatorio.");
    }

    [Fact]
    public void Depositar_MontoValido_SumaDejaElMovimientoYRegistraElEvento()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        cuenta.Depositar(Pesos(800m), Hoy, "Depósito en ventanilla");

        // Assert
        cuenta.Saldo.Should().Be(Pesos(2_000m));
        cuenta.Movimientos.Last().Should().BeEquivalentTo(new
        {
            Tipo = TipoMovimiento.Deposito,
            Monto = Pesos(800m),
            SaldoDespues = Pesos(2_000m),
            Concepto = "Depósito en ventanilla"
        });
        cuenta.Eventos.Should().ContainSingle()
            .Which.Should().Be(new DineroDepositado("1000000003", Pesos(800m), Pesos(2_000m), Hoy));
    }

    [Fact]
    public void Retirar_MasQueElSaldo_LanzaSaldoInsuficienteYNoCambiaNada()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var retirar = () => cuenta.Retirar(Pesos(5_000m), Hoy);

        // Assert
        var error = retirar.Should().Throw<SaldoInsuficienteException>()
            .WithMessage("Saldo insuficiente en la cuenta 1000000003. Disponible: DOP 1,200.00, solicitado: DOP 5,000.00.");
        error.Which.Codigo.Should().Be("saldo-insuficiente");
        error.Which.Disponible.Should().Be(Pesos(1_200m));
        cuenta.Saldo.Should().Be(Pesos(1_200m));
        cuenta.Movimientos.Should().ContainSingle("solo está el depósito inicial");
        cuenta.Eventos.Should().BeEmpty();
    }

    [Fact]
    public void Retirar_TodoElSaldo_DejaCeroYRegistraDineroRetirado()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        cuenta.Retirar(Pesos(1_200m), Hoy);

        // Assert
        cuenta.Saldo.Should().Be(Pesos(0m));
        cuenta.Eventos.Should().ContainSingle()
            .Which.Should().BeOfType<DineroRetirado>()
            .Which.SaldoNuevo.Should().Be(Pesos(0m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Depositar_MontoCeroONegativo_LanzaExcepcionDeDominio(int monto)
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var depositar = () => cuenta.Depositar(Pesos(monto), Hoy);

        // Assert
        depositar.Should().Throw<ExcepcionDeDominio>().WithMessage("El monto tiene que ser mayor que cero.");
        cuenta.Saldo.Should().Be(Pesos(1_200m));
    }

    [Fact]
    public void Depositar_EnOtraMoneda_LanzaMonedaDistinta()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        var depositar = () => cuenta.Depositar(Dinero.De(100m, Moneda.USD), Hoy);

        // Assert
        depositar.Should().Throw<MonedaDistintaException>().Which.Codigo.Should().Be("moneda-distinta");
    }

    [Fact]
    public void Operar_CuentaBloqueada_RechazaDepositosYRetiros()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();
        cuenta.Bloquear("Documentos vencidos", Hoy);

        // Act
        var depositar = () => cuenta.Depositar(Pesos(100m), Hoy);
        var retirar = () => cuenta.Retirar(Pesos(100m), Hoy);

        // Assert
        depositar.Should().Throw<CuentaBloqueadaException>()
            .WithMessage("La cuenta 1000000003 está bloqueada y no puede mover dinero.");
        retirar.Should().Throw<CuentaBloqueadaException>();
        cuenta.Saldo.Should().Be(Pesos(1_200m));
    }

    [Fact]
    public void Bloquear_DosVeces_RegistraUnSoloEvento()
    {
        // Arrange
        var cuenta = CuentaDeCarmen();

        // Act
        cuenta.Bloquear("Documentos vencidos", Hoy);
        cuenta.Bloquear("Otro motivo", Hoy);

        // Assert
        cuenta.Estado.Should().Be(EstadoCuenta.Bloqueada);
        cuenta.Eventos.Should().ContainSingle()
            .Which.Should().Be(new CuentaBloqueada("1000000003", "Documentos vencidos", Hoy));
    }
}
