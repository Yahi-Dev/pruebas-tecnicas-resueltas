// PARA USAR ESTE ARCHIVO
// Qué hace: prueba el "después" de I. El cliente depende de una interfaz de 2 métodos (fácil de simular) y
//           cada canal implementa solo los roles que usa.
// Dónde va: tests/<TuProyecto>.Tests/
// Depende de: xunit, Moq, FluentAssertions y el proyecto Solid (Solid.I.Despues).

using FluentAssertions;
using Moq;
using Solid.I.Despues;

namespace Solid.Tests;

public class I_SegregacionInterfacesTests
{
    [Fact]
    public void TieneSaldoBajo_SaldoMenorAlMinimo_DevuelveTrue()
    {
        // Arrange: solo se simula IConsultaCuenta (2 métodos), no una interfaz de 10.
        var consulta = new Mock<IConsultaCuenta>();
        consulta.Setup(c => c.ConsultarSaldo("001-0001")).Returns(1_200m);
        var alerta = new AlertaSaldoBajoService(consulta.Object);

        // Act
        var resultado = alerta.TieneSaldoBajo("001-0001", saldoMinimo: 5_000m);

        // Assert
        resultado.Should().BeTrue();
    }

    [Fact]
    public void Retirar_CajeroConFondos_DescuentaDelSaldo()
    {
        // Arrange
        var saldos = new Dictionary<string, decimal> { ["001-0001"] = 10_000m };
        var cajero = new CajeroAutomaticoService(saldos);

        // Act
        cajero.Retirar("001-0001", 2_000m);

        // Assert
        cajero.ConsultarSaldo("001-0001").Should().Be(8_000m);
    }

    [Fact]
    public void Implementaciones_CadaCanal_SoloImplementaLosRolesQueUsa()
    {
        // Assert: ninguna clase carga con métodos que no usa (antes eran NotImplementedException).
        typeof(AppConsultaService).Should().Implement<IConsultaCuenta>()
            .And.NotImplement<IOperacionesCaja>();
        typeof(CajeroAutomaticoService).Should().Implement<IOperacionesCaja>()
            .And.NotImplement<IAdministracionCuenta>();
    }
}
