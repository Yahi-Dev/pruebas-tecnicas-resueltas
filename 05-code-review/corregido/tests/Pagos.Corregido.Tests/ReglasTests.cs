// Tests de las piezas puras: comisión por marca, validación de la solicitud y manejo de la tarjeta.

using FluentAssertions;
using Pagos.Corregido.Application;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Tests;

public class ReglasTests
{
    private static readonly DateTimeOffset Hoy = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private readonly CalculadoraComision _comisiones =
        new([new ComisionVisa(), new ComisionMastercard(), new ComisionAmex()]);

    [Theory]
    [InlineData(TipoTarjeta.Visa, 1000, 25)]
    [InlineData(TipoTarjeta.Mastercard, 1000, 28)]
    [InlineData(TipoTarjeta.Amex, 1000, 35)]
    [InlineData(TipoTarjeta.Visa, 1, 0.03)]   // 0.025 -> 0.03 (con redondeo bancario saldría 0.02)
    public void Calcular_PorMarca_DevuelveLaComisionRedondeadaACentavos(TipoTarjeta tipo, decimal monto, decimal esperada)
    {
        _comisiones.Calcular(tipo, monto).Should().Be(esperada);
    }

    [Fact]
    public void Validar_SolicitudCorrecta_NoDevuelveErrores()
    {
        SolicitudPagoValidator.Validar(Solicitud(), Hoy).Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "4111111111111111", "123", "12/30", 100)]       // sin Idempotency-Key
    [InlineData("clave", "4111111111111112", "123", "12/30", 100)]  // no pasa Luhn
    [InlineData("clave", "4111111111111111", "12a", "12/30", 100)]  // CVV con letras
    [InlineData("clave", "4111111111111111", "123", "11/26", 100)]  // venció en noviembre 2026
    [InlineData("clave", "4111111111111111", "123", "2030-12", 100)] // formato distinto a MM/AA
    [InlineData("clave", "4111111111111111", "123", "12/30", 0)]    // monto cero
    [InlineData("clave", "4111111111111111", "123", "12/30", 10.555)] // 3 decimales
    [InlineData("clave", "4111111111111111", "123", "12/30", 500001)] // pasa del máximo
    public void Validar_DatoIncorrecto_DevuelveUnError(string clave, string tarjeta, string cvv, string vencimiento, decimal monto)
    {
        var solicitud = Solicitud() with { ClaveIdempotencia = clave, NumeroTarjeta = tarjeta, Cvv = cvv, Vencimiento = vencimiento, Monto = monto };

        SolicitudPagoValidator.Validar(solicitud, Hoy).Should().ContainSingle();
    }

    [Fact]
    public void Validar_TarjetaQueVenceEsteMes_SigueVigente()
    {
        SolicitudPagoValidator.Validar(Solicitud() with { Vencimiento = "12/26" }, Hoy).Should().BeEmpty();
    }

    [Fact]
    public void ToString_DeLaSolicitud_NoMuestraLaTarjetaNiElCvv()
    {
        var texto = Solicitud().ToString();

        texto.Should().Contain("**** 1111").And.NotContain("4111111111111111").And.NotContain("Cvv");
    }

    [Theory]
    [InlineData("4111111111111111", true)]
    [InlineData("5500005555555559", true)]
    [InlineData("4111111111111112", false)]
    [InlineData("4111-1111-1111-1111", false)]
    public void PasaLuhn_DetectaNumerosMalDigitados(string numero, bool esperado)
    {
        Tarjeta.PasaLuhn(numero).Should().Be(esperado);
    }

    [Fact]
    public void Enmascarar_DejaSoloLosUltimos4()
    {
        Tarjeta.Enmascarar("4111111111111111").Should().Be("**** 1111");
    }

    private static SolicitudPago Solicitud() =>
        new("clave-001", 1, 10, "4111111111111111", "123", "12/30", TipoTarjeta.Visa, 1_000m);
}
