// PARA USAR ESTE ARCHIVO
// Qué hace: demuestra que el RowVersion detecta de verdad el conflicto (también en SQLite) y que el servicio responde Conflicto.
// Dónde va: proyecto de tests.
// Depende de: BaseDatosPrueba, AppDbContext (ActualizarRowVersionSiEsSqlite), TransferenciaService.

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Transferencias.Api.Application.Common;
using Transferencias.Api.Application.Transferencias;

namespace Transferencias.Tests;

public class ConcurrenciaTests : IDisposable
{
    private readonly BaseDatosPrueba _bd = new();

    public void Dispose() => _bd.Dispose();

    [Fact]
    public async Task GuardarCuenta_OtroContextoGuardoPrimero_LanzaDbUpdateConcurrencyException()
    {
        // Arrange: dos "usuarios" cargan la misma cuenta (los dos leen el mismo RowVersion).
        await using var usuario1 = _bd.CrearContexto();
        await using var usuario2 = _bd.CrearContexto();
        var cuentaDe1 = await usuario1.Cuentas.SingleAsync(c => c.Id == 1);
        var cuentaDe2 = await usuario2.Cuentas.SingleAsync(c => c.Id == 1);

        cuentaDe1.Saldo -= 100m;
        await usuario1.SaveChangesAsync(); // el primero guarda: el RowVersion cambia en la base

        // Act
        cuentaDe2.Saldo -= 200m;
        var accion = () => usuario2.SaveChangesAsync();

        // Assert: el segundo manda WHERE RowVersion = @viejo, afecta 0 filas y EF lanza la excepción.
        await accion.Should().ThrowAsync<DbUpdateConcurrencyException>();
        (await _bd.SaldoAsync(1)).Should().Be(9_900m); // quedó lo del primero; no se pisó con lo del segundo
    }

    [Fact]
    public async Task Transferir_OtroUsuarioModificaLaCuentaAntesDeGuardar_DevuelveConflictoYNoCambiaNada()
    {
        // Arrange
        await using var db = _bd.CrearContexto(new OtroUsuarioGuardaPrimeroInterceptor());
        var servicio = new TransferenciaService(db);

        // Act
        var resultado = await servicio.TransferirAsync(new CrearTransferenciaDto(1, 2, 1_000m, "Pago"));

        // Assert
        resultado.Error.Should().Be(TipoError.Conflicto);
        (await _bd.SaldoAsync(1)).Should().Be(10_000m);
        (await _bd.SaldoAsync(2)).Should().Be(5_000m);
        (await _bd.ContarMovimientosAsync()).Should().Be(0);
    }

    // Simula que otra petición actualizó la cuenta 1 justo entre la lectura del servicio y su SaveChanges.
    // OJO: randomblob es de SQLite; en SQL Server bastaría cualquier UPDATE (rowversion cambia solo).
    private sealed class OtroUsuarioGuardaPrimeroInterceptor : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await eventData.Context!.Database.ExecuteSqlRawAsync(
                "UPDATE Cuentas SET RowVersion = randomblob(8) WHERE Id = 1", cancellationToken);
            return result;
        }
    }
}
