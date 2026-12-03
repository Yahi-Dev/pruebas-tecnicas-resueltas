// PARA USAR ESTE ARCHIVO
// Qué hace: tests del servicio contra SQLite en memoria: éxito, validaciones, 404, saldo insuficiente y rollback real.
// Dónde va: proyecto de tests.
// Depende de: BaseDatosPrueba, TransferenciaService. Datos semilla: cuenta 1 = 10,000 | cuenta 2 = 5,000.

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Transferencias.Api.Application.Common;
using Transferencias.Api.Application.Transferencias;
using Transferencias.Api.Domain;

namespace Transferencias.Tests;

public class TransferenciaServiceTests : IDisposable
{
    // xUnit crea una instancia por test: cada test tiene su propia base limpia.
    private readonly BaseDatosPrueba _bd = new();

    public void Dispose() => _bd.Dispose();

    [Fact]
    public async Task Transferir_DatosValidos_MueveElDineroYCreaDosMovimientos()
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, 1_500m, "Pago de alquiler"));

        // Assert
        resultado.EsExitoso.Should().BeTrue();
        resultado.Valor!.SaldoDisponibleOrigen.Should().Be(8_500m);
        (await _bd.SaldoAsync(1)).Should().Be(8_500m);
        (await _bd.SaldoAsync(2)).Should().Be(6_500m);

        await using var verificacion = _bd.CrearContexto();
        var movimientos = await verificacion.Movimientos.ToListAsync();
        movimientos.Should().HaveCount(2);
        movimientos.Should().OnlyContain(m => m.Referencia == resultado.Valor.Referencia && m.Monto == 1_500m);
        movimientos.Should().ContainSingle(m => m.Tipo == TipoMovimiento.Debito && m.CuentaId == 1);
        movimientos.Should().ContainSingle(m => m.Tipo == TipoMovimiento.Credito && m.CuentaId == 2);
    }

    [Fact]
    public async Task Transferir_MontoIgualAlSaldo_DejaLaCuentaEnCero()
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, 10_000m, null));

        // Assert
        resultado.EsExitoso.Should().BeTrue();
        (await _bd.SaldoAsync(1)).Should().Be(0m);
    }

    [Fact]
    public async Task Transferir_SaldoInsuficiente_DevuelveErrorYNoCambiaNada()
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, 10_000.01m, null));

        // Assert
        resultado.Error.Should().Be(TipoError.SaldoInsuficiente);
        (await _bd.SaldoAsync(1)).Should().Be(10_000m);
        (await _bd.SaldoAsync(2)).Should().Be(5_000m);
        (await _bd.ContarMovimientosAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(999, 2)] // origen no existe
    [InlineData(1, 999)] // destino no existe
    public async Task Transferir_CuentaInexistente_DevuelveNoEncontrado(int origenId, int destinoId)
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(origenId, destinoId, 100m, null));

        // Assert
        resultado.Error.Should().Be(TipoError.NoEncontrado);
        (await _bd.ContarMovimientosAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(10.555)] // más de 2 decimales
    public async Task Transferir_MontoInvalido_DevuelveErrorDeValidacion(double monto)
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, (decimal)monto, null));

        // Assert
        resultado.Error.Should().Be(TipoError.Validacion);
        (await _bd.SaldoAsync(1)).Should().Be(10_000m);
    }

    [Fact]
    public async Task Transferir_MismaCuenta_DevuelveErrorDeValidacion()
    {
        // Arrange
        await using var db = _bd.CrearContexto();
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 1, 100m, null));

        // Assert
        resultado.Error.Should().Be(TipoError.Validacion);
        (await _bd.ContarMovimientosAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Transferir_FallaDespuesDeGuardarYAntesDelCommit_HaceRollbackDeTodo()
    {
        // Arrange: el interceptor deja que SaveChanges escriba débito, crédito y movimientos, y luego lanza una excepción.
        var fallo = new FallaAntesDelCommitInterceptor();
        await using var db = _bd.CrearContexto(fallo);
        var servicio = new TransferenciaService(db);

        // Act
        var accion = () => servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, 1_000m, "Se va a caer"));

        // Assert
        await accion.Should().ThrowAsync<InvalidOperationException>();
        fallo.MovimientosEscritosAntesDelFallo.Should().Be(2); // sí llegaron a la base (dentro de la transacción)...
        (await _bd.ContarMovimientosAsync()).Should().Be(0);   // ...y el rollback los deshizo
        (await _bd.SaldoAsync(1)).Should().Be(10_000m);
        (await _bd.SaldoAsync(2)).Should().Be(5_000m);
    }

    // OJO: SavedChangesAsync corre DESPUÉS de que SaveChanges ejecutó los UPDATE/INSERT y ANTES del Commit del servicio.
    private sealed class FallaAntesDelCommitInterceptor : SaveChangesInterceptor
    {
        public int MovimientosEscritosAntesDelFallo { get; private set; }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            // Esta consulta usa la transacción abierta: ve lo que SaveChanges acaba de escribir.
            MovimientosEscritosAntesDelFallo = await eventData.Context!.Set<Movimiento>().CountAsync(cancellationToken);
            throw new InvalidOperationException("Fallo simulado después del débito y antes del Commit.");
        }
    }
}
