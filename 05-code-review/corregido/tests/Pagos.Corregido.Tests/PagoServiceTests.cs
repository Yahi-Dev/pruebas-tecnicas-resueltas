// Tests del servicio corregido con Moq: la pasarela, la base de datos y el correo son falsos.
// Cada test demuestra uno de los comentarios de REVISION.md.

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pagos.Corregido.Application;
using Pagos.Corregido.Domain;

namespace Pagos.Corregido.Tests;

public class PagoServiceTests
{
    private const string TarjetaValida = "4111111111111111";

    private readonly Mock<IPasarelaPagos> _pasarela = new();
    private readonly Mock<IPagoRepository> _repositorio = new();
    private readonly Mock<INotificador> _notificador = new();
    private readonly PagoService _servicio;

    public PagoServiceTests()
    {
        _repositorio.Setup(r => r.BuscarPrestamoAsync(10, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrestamoCliente { PrestamoId = 10, ClienteId = 1, SaldoPendiente = 50_000m, EmailCliente = "cliente@correo.com" });

        _pasarela.Setup(p => p.CobrarAsync(It.IsAny<SolicitudCobro>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaCobro(true, "A1B2C3", "Aprobada"));

        var comisiones = new CalculadoraComision([new ComisionVisa(), new ComisionMastercard(), new ComisionAmex()]);
        _servicio = new PagoService(_pasarela.Object, _repositorio.Object, _notificador.Object, comisiones,
            new RelojFijo(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero)), NullLogger<PagoService>.Instance);
    }

    private static SolicitudPago Solicitud(decimal monto = 1_000m, string clave = "clave-001", string tarjeta = TarjetaValida) =>
        new(clave, ClienteId: 1, PrestamoId: 10, tarjeta, Cvv: "123", Vencimiento: "12/30", TipoTarjeta.Visa, monto);

    [Fact]
    public async Task ProcesarAsync_SolicitudValida_CobraMontoMasComisionYGuardaSinDatosSensibles()
    {
        Pago? guardado = null;
        _repositorio.Setup(r => r.RegistrarAprobadoAsync(It.IsAny<Pago>(), It.IsAny<CancellationToken>()))
            .Callback<Pago, CancellationToken>((p, _) => guardado = p);

        var resultado = await _servicio.ProcesarAsync(Solicitud(), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Aprobado);
        resultado.CodigoAutorizacion.Should().Be("A1B2C3");
        _pasarela.Verify(p => p.CobrarAsync(It.Is<SolicitudCobro>(c => c.Total == 1_025m && c.ClaveIdempotencia == "clave-001"),
            It.IsAny<CancellationToken>()), Times.Once);
        guardado!.Ultimos4Tarjeta.Should().Be("1111");
        guardado.Comision.Should().Be(25m);
        _notificador.Verify(n => n.EnviarComprobanteAsync("cliente@correo.com", It.IsAny<Pago>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcesarAsync_ClaveYaProcesada_DevuelveElMismoPagoSinCobrarOtraVez()
    {
        var existente = new Pago { Id = Guid.NewGuid(), ClaveIdempotencia = "clave-001", CodigoAutorizacion = "ZZ9988" };
        _repositorio.Setup(r => r.BuscarPorClaveAsync("clave-001", It.IsAny<CancellationToken>())).ReturnsAsync(existente);

        var resultado = await _servicio.ProcesarAsync(Solicitud(), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Aprobado);
        resultado.PagoId.Should().Be(existente.Id);
        _pasarela.Verify(p => p.CobrarAsync(It.IsAny<SolicitudCobro>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarAsync_PasarelaRechaza_NoGuardaNiNotifica()
    {
        _pasarela.Setup(p => p.CobrarAsync(It.IsAny<SolicitudCobro>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RespuestaCobro(false, "", "Fondos insuficientes"));

        var resultado = await _servicio.ProcesarAsync(Solicitud(), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Rechazado);
        resultado.Errores.Should().ContainSingle().Which.Should().Be("Fondos insuficientes");
        _repositorio.Verify(r => r.RegistrarAprobadoAsync(It.IsAny<Pago>(), It.IsAny<CancellationToken>()), Times.Never);
        _notificador.Verify(n => n.EnviarComprobanteAsync(It.IsAny<string>(), It.IsAny<Pago>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarAsync_MontoMayorAlSaldoDelPrestamo_NoCobra()
    {
        var resultado = await _servicio.ProcesarAsync(Solicitud(monto: 60_000m), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Invalido);
        _pasarela.Verify(p => p.CobrarAsync(It.IsAny<SolicitudCobro>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarAsync_PrestamoDeOtroCliente_NoCobra()
    {
        var solicitud = Solicitud() with { ClienteId = 2 };   // el préstamo 10 es del cliente 1

        var resultado = await _servicio.ProcesarAsync(solicitud, CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Invalido);
        _pasarela.Verify(p => p.CobrarAsync(It.IsAny<SolicitudCobro>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcesarAsync_TarjetaInvalida_NoLlamaNiALaBaseNiALaPasarela()
    {
        var resultado = await _servicio.ProcesarAsync(Solicitud(tarjeta: "4111111111111112"), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Invalido);
        _repositorio.VerifyNoOtherCalls();
        _pasarela.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ProcesarAsync_FallaElCorreo_ElPagoSigueAprobado()
    {
        _notificador.Setup(n => n.EnviarComprobanteAsync(It.IsAny<string>(), It.IsAny<Pago>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var resultado = await _servicio.ProcesarAsync(Solicitud(), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Aprobado);
    }

    [Fact]
    public async Task ProcesarAsync_DosPeticionesConLaMismaClaveALaVez_DevuelveElPagoQueQuedoGuardado()
    {
        var ganador = new Pago { Id = Guid.NewGuid(), ClaveIdempotencia = "clave-001", CodigoAutorizacion = "A1B2C3" };
        _repositorio.SetupSequence(r => r.BuscarPorClaveAsync("clave-001", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pago?)null)     // al empezar todavía no existe
            .ReturnsAsync(ganador);        // después del choque con el índice único
        _repositorio.Setup(r => r.RegistrarAprobadoAsync(It.IsAny<Pago>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PagoDuplicadoException("clave-001"));

        var resultado = await _servicio.ProcesarAsync(Solicitud(), CancellationToken.None);

        resultado.Estado.Should().Be(EstadoPago.Aprobado);
        resultado.PagoId.Should().Be(ganador.Id);
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }
}
