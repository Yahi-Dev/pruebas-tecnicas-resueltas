// PARA USAR ESTE ARCHIVO
// Qué hace: tests de Transferir. El más importante es DestinoBloqueado: prueba que las reglas de las dos cuentas se
//           revisan ANTES de mover dinero, así un error nunca deja al origen debitado y al destino sin acreditar.

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using FluentAssertions;

namespace Banca.Tests.Dominio;

public class TransferenciaTests
{
    private static readonly DateTime Hoy = new(2026, 12, 3, 14, 0, 0, DateTimeKind.Utc);

    private static Dinero Pesos(decimal monto) => Dinero.De(monto, Moneda.DOP);

    private static Cuenta Nueva(string numero, string titular, Dinero saldo)
    {
        var cuenta = Cuenta.Abrir(numero, titular, saldo.Moneda, Hoy);
        cuenta.Depositar(saldo, Hoy, "Depósito inicial");
        cuenta.LimpiarEventos();
        return cuenta;
    }

    [Fact]
    public void Transferir_ConFondos_MueveElDineroEnLasDosCuentasYRegistraUnSoloEvento()
    {
        // Arrange
        var ana = Nueva("1000000001", "Ana Martínez", Pesos(25_000m));
        var luis = Nueva("1000000002", "Luis Rodríguez", Pesos(8_500m));

        // Act
        ana.Transferir(luis, Pesos(5_000m), Hoy);

        // Assert
        ana.Saldo.Should().Be(Pesos(20_000m));
        luis.Saldo.Should().Be(Pesos(13_500m));
        ana.Movimientos.Last().Should().BeEquivalentTo(new { Tipo = TipoMovimiento.TransferenciaEnviada, Concepto = "Transferencia a 1000000002" });
        luis.Movimientos.Last().Should().BeEquivalentTo(new { Tipo = TipoMovimiento.TransferenciaRecibida, Concepto = "Transferencia de 1000000001" });
        ana.Eventos.Should().ContainSingle()
            .Which.Should().Be(new TransferenciaRealizada("1000000001", "1000000002", Pesos(5_000m), Hoy));
        luis.Eventos.Should().BeEmpty();
    }

    [Fact]
    public void Transferir_SinFondos_NoCambiaNingunaDeLasDosCuentas()
    {
        // Arrange
        var carmen = Nueva("1000000003", "Carmen Peña", Pesos(1_200m));
        var luis = Nueva("1000000002", "Luis Rodríguez", Pesos(8_500m));

        // Act
        var transferir = () => carmen.Transferir(luis, Pesos(5_000m), Hoy);

        // Assert
        transferir.Should().Throw<SaldoInsuficienteException>();
        carmen.Saldo.Should().Be(Pesos(1_200m));
        luis.Saldo.Should().Be(Pesos(8_500m));
        luis.Movimientos.Should().ContainSingle();
    }

    [Fact]
    public void Transferir_DestinoBloqueado_NoLeQuitaNadaAlOrigen()
    {
        // Arrange
        var ana = Nueva("1000000001", "Ana Martínez", Pesos(25_000m));
        var rosa = Nueva("1000000005", "Rosa Castillo", Pesos(2_000m));
        rosa.Bloquear("Documentos vencidos", Hoy);

        // Act
        var transferir = () => ana.Transferir(rosa, Pesos(1_000m), Hoy);

        // Assert
        transferir.Should().Throw<CuentaBloqueadaException>().WithMessage("La cuenta 1000000005 está bloqueada*");
        ana.Saldo.Should().Be(Pesos(25_000m));
        ana.Movimientos.Should().ContainSingle();
        ana.Eventos.Should().BeEmpty();
    }

    [Fact]
    public void Transferir_ACuentaEnOtraMoneda_LanzaMonedaDistintaYNoCambiaNada()
    {
        // Arrange
        var ana = Nueva("1000000001", "Ana Martínez", Pesos(25_000m));
        var jose = Nueva("1000000004", "José Fernández", Dinero.De(3_000m, Moneda.USD));

        // Act
        var transferir = () => ana.Transferir(jose, Pesos(1_000m), Hoy);

        // Assert
        transferir.Should().Throw<MonedaDistintaException>()
            .WithMessage("No se pueden mezclar monedas: se esperaba USD y llegó DOP.");
        ana.Saldo.Should().Be(Pesos(25_000m));
        jose.Saldo.Should().Be(Dinero.De(3_000m, Moneda.USD));
    }

    [Fact]
    public void Transferir_ALaMismaCuenta_LanzaExcepcionDeDominio()
    {
        // Arrange
        var ana = Nueva("1000000001", "Ana Martínez", Pesos(25_000m));

        // Act
        var transferir = () => ana.Transferir(ana, Pesos(100m), Hoy);

        // Assert
        transferir.Should().Throw<ExcepcionDeDominio>().WithMessage("No se puede transferir a la misma cuenta.");
    }
}
