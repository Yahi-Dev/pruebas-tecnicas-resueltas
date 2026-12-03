using Compartido;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Notificaciones.Api.Mensajeria;

namespace Tests.Notificaciones;

public class ProcesadorMovimientosTests
{
    private readonly RegistroNotificaciones _registro = new();
    private readonly ProcesadorMovimientos _procesador;

    public ProcesadorMovimientosTests()
    {
        _procesador = new ProcesadorMovimientos(_registro, new MensajesProcesados(), NullLogger<ProcesadorMovimientos>.Instance);
    }

    private static MovimientoRealizado Movimiento(string cuenta = "1001") =>
        new(Guid.NewGuid(), cuenta, "Deposito", 100m, 5100m, DateTime.UtcNow, "prueba");

    [Fact]
    public async Task El_mismo_mensaje_dos_veces_se_procesa_una_sola_vez()
    {
        var mensaje = Movimiento();

        var primera = await _procesador.ProcesarAsync(mensaje);
        var segunda = await _procesador.ProcesarAsync(mensaje);

        primera.Should().BeTrue();
        segunda.Should().BeFalse();
        _registro.Todas().Should().HaveCount(1);
    }

    [Fact]
    public async Task Mensajes_distintos_se_procesan_todos()
    {
        await _procesador.ProcesarAsync(Movimiento("1001"));
        await _procesador.ProcesarAsync(Movimiento("1002"));

        _registro.Todas().Should().HaveCount(2);
    }
}
