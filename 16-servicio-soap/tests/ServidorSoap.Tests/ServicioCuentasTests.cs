// PARA USAR ESTE ARCHIVO
// Qué hace: tests unitarios de la implementación del servicio (sin HTTP): datos correctos y faults de negocio.
// Dónde va: tests/ServidorSoap.Tests/
// Depende de: ServidorSoap (ServicioCuentas, RepositorioCuentas) y Contratos.
// OJO: aquí se atrapa CoreWCF.FaultException (es lo que lanza el servidor); el test de punta a punta atrapa
//      System.ServiceModel.FaultException (lo que recibe el cliente). Por eso van en archivos separados.

using Contratos;
using CoreWCF;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using ServidorSoap;

namespace ServidorSoap.Tests;

public class ServicioCuentasTests
{
    // Repositorio nuevo por test: cada uno parte de los mismos saldos de ejemplo.
    private static ServicioCuentas CrearServicio() => new(new RepositorioCuentas(), NullLogger<ServicioCuentas>.Instance);

    [Fact]
    public async Task ConsultarSaldo_CuentaExistente_DevuelveTitularYSaldo()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var saldo = await servicio.ConsultarSaldoAsync(" 1001-0001 ");

        // Assert
        saldo.NumeroCuenta.Should().Be("1001-0001");
        saldo.Titular.Should().Be("Ana Pérez");
        saldo.SaldoDisponible.Should().Be(25_000.00m);
        saldo.FechaConsultaUtc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task ConsultarSaldo_CuentaInexistente_LanzaFaultCuentaNoExiste()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.ConsultarSaldoAsync("9999-9999");

        // Assert
        var fault = await accion.Should().ThrowAsync<FaultException<ErrorServicio>>();
        fault.Which.Detail.Codigo.Should().Be(CodigosError.CuentaNoExiste);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ConsultarSaldo_NumeroVacio_LanzaFaultDatosInvalidos(string numero)
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.ConsultarSaldoAsync(numero);

        // Assert
        (await accion.Should().ThrowAsync<FaultException<ErrorServicio>>()).Which.Detail.Codigo.Should().Be(CodigosError.DatosInvalidos);
    }

    [Fact]
    public async Task RegistrarDeposito_MontoValido_SumaAlSaldoYDevuelveComprobante()
    {
        // Arrange
        var servicio = CrearServicio();
        var solicitud = new DepositoSolicitud { NumeroCuenta = "1001-0002", Monto = 499.25m, Concepto = "Prueba" };

        // Act
        var comprobante = await servicio.RegistrarDepositoAsync(solicitud);

        // Assert
        comprobante.NumeroComprobante.Should().Be("DEP-000001");
        comprobante.SaldoNuevo.Should().Be(2_000.00m); // 1,500.75 + 499.25
        (await servicio.ConsultarSaldoAsync("1001-0002")).SaldoDisponible.Should().Be(2_000.00m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(10.555)]
    public async Task RegistrarDeposito_MontoInvalido_LanzaFaultMontoInvalidoYNoCambiaElSaldo(decimal monto)
    {
        // Arrange
        var servicio = CrearServicio();
        var solicitud = new DepositoSolicitud { NumeroCuenta = "1001-0001", Monto = monto };

        // Act
        var accion = () => servicio.RegistrarDepositoAsync(solicitud);

        // Assert
        (await accion.Should().ThrowAsync<FaultException<ErrorServicio>>()).Which.Detail.Codigo.Should().Be(CodigosError.MontoInvalido);
        (await servicio.ConsultarSaldoAsync("1001-0001")).SaldoDisponible.Should().Be(25_000.00m);
    }

    [Fact]
    public async Task RegistrarDeposito_CuentaInexistente_LanzaFaultCuentaNoExiste()
    {
        // Arrange
        var servicio = CrearServicio();

        // Act
        var accion = () => servicio.RegistrarDepositoAsync(new DepositoSolicitud { NumeroCuenta = "0000-0000", Monto = 100m });

        // Assert
        (await accion.Should().ThrowAsync<FaultException<ErrorServicio>>()).Which.Detail.Codigo.Should().Be(CodigosError.CuentaNoExiste);
    }
}
