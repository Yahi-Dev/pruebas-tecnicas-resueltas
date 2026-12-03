// PARA USAR ESTE ARCHIVO
// Qué hace: tests de punta a punta: llaman al servidor real por HTTP con ChannelFactory<IServicioCuentas>, igual que
//           ClienteSoap, y revisan que el WSDL se publique.
// Dónde va: tests/ServidorSoap.Tests/
// Depende de: ServidorSoapFixture.cs, Contratos y System.ServiceModel.Http 8.1.2.

using System.ServiceModel;
using Contratos;
using FluentAssertions;

namespace ServidorSoap.Tests;

public class PuntaAPuntaTests : IClassFixture<ServidorSoapFixture>
{
    private readonly ServidorSoapFixture _servidor;

    public PuntaAPuntaTests(ServidorSoapFixture servidor)
    {
        _servidor = servidor;
    }

    // Misma forma de conectarse que ClienteSoap/Program.cs.
    private ChannelFactory<IServicioCuentas> CrearFabrica() =>
        new(new BasicHttpBinding { SendTimeout = TimeSpan.FromSeconds(10) }, new EndpointAddress(_servidor.UrlServicio));

    [Fact]
    public async Task ConsultarSaldo_PorSoap_DevuelveLaCuenta()
    {
        // Arrange
        var fabrica = CrearFabrica();
        var canal = fabrica.CreateChannel();

        // Act
        var saldo = await canal.ConsultarSaldoAsync("2002-0001");

        // Assert
        saldo.Titular.Should().Be("Carmen Díaz");
        saldo.Moneda.Should().Be("USD");
        ((ICommunicationObject)canal).Close();
        fabrica.Close();
    }

    [Fact]
    public async Task RegistrarDeposito_PorSoap_DevuelveComprobanteYElSaldoCambia()
    {
        // Arrange
        var fabrica = CrearFabrica();
        var canal = fabrica.CreateChannel();
        var antes = await canal.ConsultarSaldoAsync("1001-0001");

        // Act
        var comprobante = await canal.RegistrarDepositoAsync(new DepositoSolicitud { NumeroCuenta = "1001-0001", Monto = 250.40m });

        // Assert
        comprobante.NumeroComprobante.Should().StartWith("DEP-");
        comprobante.SaldoNuevo.Should().Be(antes.SaldoDisponible + 250.40m);
        (await canal.ConsultarSaldoAsync("1001-0001")).SaldoDisponible.Should().Be(comprobante.SaldoNuevo);
        ((ICommunicationObject)canal).Close();
        fabrica.Close();
    }

    [Fact]
    public async Task ConsultarSaldo_CuentaInexistente_ElClienteRecibeFaultTipadoYElCanalSigueVivo()
    {
        // Arrange
        var fabrica = CrearFabrica();
        var canal = fabrica.CreateChannel();

        // Act
        var accion = () => canal.ConsultarSaldoAsync("9999-9999");

        // Assert: llega System.ServiceModel.FaultException<ErrorServicio> con el detalle que armó el servidor.
        var fault = await accion.Should().ThrowAsync<FaultException<ErrorServicio>>();
        fault.Which.Detail.Codigo.Should().Be(CodigosError.CuentaNoExiste);
        ((ICommunicationObject)canal).State.Should().Be(CommunicationState.Opened);
        ((ICommunicationObject)canal).Close();
        fabrica.Close();
    }

    [Fact]
    public async Task Wsdl_GetConQueryWsdl_PublicaLasDosOperaciones()
    {
        // Arrange
        using var http = new HttpClient();

        // Act
        var wsdl = await http.GetStringAsync(_servidor.UrlServicio + "?wsdl");

        // Assert
        wsdl.Should().Contain("wsdl:definitions")
            .And.Contain("ConsultarSaldo")
            .And.Contain("RegistrarDeposito")
            .And.Contain("ErrorServicioFault");
    }
}
