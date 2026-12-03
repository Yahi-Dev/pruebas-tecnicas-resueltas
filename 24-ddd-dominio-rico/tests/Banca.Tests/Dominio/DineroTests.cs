// PARA USAR ESTE ARCHIVO
// Qué hace: tests del value object Dinero: igualdad por valor, inmutabilidad y las reglas de moneda y decimales.
//           Sin base, sin DI y sin mocks.

using Banca.Domain.Comun;
using FluentAssertions;

namespace Banca.Tests.Dominio;

public class DineroTests
{
    [Fact]
    public void De_MismoMontoYMoneda_SonIgualesAunqueSeanDosInstancias()
    {
        // Act
        var a = Dinero.De(100m, Moneda.DOP);
        var b = Dinero.De(100.00m, Moneda.DOP);

        // Assert
        a.Should().Be(b);
        (a == b).Should().BeTrue();
        ReferenceEquals(a, b).Should().BeFalse();
    }

    [Fact]
    public void De_MismoMontoOtraMoneda_NoSonIguales()
    {
        // Act
        var pesos = Dinero.De(100m, Moneda.DOP);
        var dolares = Dinero.De(100m, Moneda.USD);

        // Assert
        pesos.Should().NotBe(dolares);
    }

    [Fact]
    public void Sumar_MismaMoneda_DevuelveOtroDineroSinCambiarLosOriginales()
    {
        // Arrange
        var cien = Dinero.De(100m, Moneda.DOP);
        var cincuenta = Dinero.De(50.25m, Moneda.DOP);

        // Act
        var total = cien + cincuenta;

        // Assert
        total.Should().Be(Dinero.De(150.25m, Moneda.DOP));
        cien.Monto.Should().Be(100m);
        cincuenta.Monto.Should().Be(50.25m);
    }

    [Fact]
    public void Restar_MasDeLoQueHay_DevuelveNegativoPorqueEsaReglaEsDeLaCuenta()
    {
        // Act
        var resultado = Dinero.De(100m, Moneda.DOP) - Dinero.De(150m, Moneda.DOP);

        // Assert
        resultado.Should().Be(Dinero.De(-50m, Moneda.DOP));
    }

    [Fact]
    public void Sumar_MonedasDistintas_LanzaMonedaDistinta()
    {
        // Act
        var sumar = () => Dinero.De(100m, Moneda.DOP) + Dinero.De(1m, Moneda.USD);

        // Assert
        sumar.Should().Throw<MonedaDistintaException>()
            .WithMessage("No se pueden mezclar monedas: se esperaba DOP y llegó USD.");
    }

    [Fact]
    public void Comparar_MonedasDistintas_LanzaMonedaDistinta()
    {
        // Act
        var comparar = () => Dinero.De(100m, Moneda.DOP) < Dinero.De(1m, Moneda.USD);

        // Assert
        comparar.Should().Throw<MonedaDistintaException>();
    }

    [Fact]
    public void De_MasDeDosDecimales_LanzaExcepcionDeDominio()
    {
        // Act
        var crear = () => Dinero.De(10.555m, Moneda.DOP);

        // Assert
        crear.Should().Throw<ExcepcionDeDominio>().WithMessage("El monto 10.555 tiene más de 2 decimales.");
    }

    [Fact]
    public void De_MonedaQueNoExiste_LanzaExcepcionDeDominio()
    {
        // Act
        var crear = () => Dinero.De(10m, (Moneda)99);

        // Assert
        crear.Should().Throw<ExcepcionDeDominio>().WithMessage("La moneda 99 no existe.");
    }

    [Fact]
    public void ToString_MontoConMiles_SaleConLaMonedaYDosDecimales()
    {
        // Act
        var texto = Dinero.De(1_500.5m, Moneda.DOP).ToString();

        // Assert
        texto.Should().Be("DOP 1,500.50");
    }
}
