using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Patrones.Observer;
using Patrones.Repositorio;
using Patrones.Servicios;
using Patrones.Singleton;

namespace Patrones.Tests;

public class ObserverTests : BaseDePrueba
{
    private readonly Mock<INotificador> _notificador = new();

    // El servicio armado a mano, para decidir qué observadores recibe.
    private TransferenciaService Servicio(IServiceScope scope, params ITransferenciaObserver[] observadores) => new(
        scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
        observadores,
        new RelojFijo(Hoy),
        Proveedor.GetRequiredService<ILogger<TransferenciaService>>());

    private AlertaTransaccionGrande Alerta() =>
        new(Proveedor.GetRequiredService<TasaDeCambio>(), _notificador.Object, NullLogger<AlertaTransaccionGrande>.Instance);

    [Fact]
    public async Task TransferirAsync_MontoGrande_AvisaACumplimientoYAlCliente()
    {
        // Arrange: 650,000 pesos a 60.00 son 10,833.33 USD; el umbral es 10,000 USD.
        using var scope = NuevoScope();
        var servicio = Servicio(scope, Alerta(), new AvisoAlCliente(_notificador.Object));

        // Act
        await servicio.TransferirAsync("1000000003", "1000000002", 650_000m);

        // Assert
        _notificador.Verify(n => n.EnviarAsync(AlertaTransaccionGrande.Cumplimiento,
            It.Is<string>(m => m.Contains("650,000.00 pesos (10,833.33 USD) desde la cuenta 1000000003 de Carmen Peña")),
            It.IsAny<CancellationToken>()), Times.Once);
        _notificador.Verify(n => n.EnviarAsync("Carmen Peña",
            "Transferiste 650,000.00 a la cuenta terminada en 0002. Saldo disponible: 250,000.00.",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TransferirAsync_MontoPequeno_SoloAvisaAlCliente()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = Servicio(scope, Alerta(), new AvisoAlCliente(_notificador.Object));

        // Act
        await servicio.TransferirAsync("1000000001", "1000000004", 1_000m);

        // Assert
        _notificador.Verify(n => n.EnviarAsync(AlertaTransaccionGrande.Cumplimiento, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _notificador.Verify(n => n.EnviarAsync("Ana Martínez", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TransferirAsync_UnObservadorFalla_LaTransferenciaQuedaYLosDemasSeEnteran()
    {
        // Arrange: el primer observador revienta (el correo está caído).
        var falla = new Mock<ITransferenciaObserver>();
        falla.Setup(o => o.NotificarAsync(It.IsAny<TransferenciaRealizada>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("El servidor de correo no responde."));
        using var scope = NuevoScope();
        var servicio = Servicio(scope, falla.Object, new AvisoAlCliente(_notificador.Object));

        // Act
        var hecha = await servicio.TransferirAsync("1000000001", "1000000004", 1_000m);

        // Assert
        CuentaGuardada("1000000001").Saldo.Should().Be(2_500m);
        _notificador.Verify(n => n.EnviarAsync("Ana Martínez", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        Logs.Mensajes.Should().Contain(m => m.StartsWith("Error: El observador ") && m.EndsWith($"falló con la transferencia {hecha.Referencia}"));
    }

    [Fact]
    public async Task TransferirAsync_DesdeDI_AvisanLosDosObservadoresRegistrados()
    {
        // Arrange
        using var scope = NuevoScope();
        var observadores = scope.ServiceProvider.GetServices<ITransferenciaObserver>();
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Act
        await servicio.TransferirAsync("1000000003", "1000000002", 650_000m);

        // Assert: el orden de aviso es el orden de registro.
        observadores.Select(o => o.GetType()).Should().Equal(typeof(AlertaTransaccionGrande), typeof(AvisoAlCliente));
        Logs.Mensajes.Should().Contain(m => m.StartsWith("Warning: Transacción grande TRF-"));
        Logs.Mensajes.Should().Contain(m => m.StartsWith("Information: Aviso a cumplimiento@banco.local: Revisar la transferencia TRF-"));
        Logs.Mensajes.Should().Contain("Information: Aviso a Carmen Peña: Transferiste 650,000.00 a la cuenta terminada en 0002. Saldo disponible: 250,000.00.");
    }
}
