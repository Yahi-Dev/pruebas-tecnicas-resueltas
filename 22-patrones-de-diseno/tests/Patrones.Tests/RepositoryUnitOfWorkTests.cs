using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Patrones.Datos;
using Patrones.Dominio;
using Patrones.Repositorio;
using Patrones.Servicios;

namespace Patrones.Tests;

public class RepositoryUnitOfWorkTests : BaseDePrueba
{
    [Fact]
    public async Task TransferirAsync_SaldoSuficiente_GuardaLosDosSaldosYLaTransaccionJuntos()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Act
        var hecha = await servicio.TransferirAsync("1000000001", "1000000004", 1_000m);

        // Assert: se lee con un DbContext nuevo, para ver lo que de verdad quedó en la base.
        CuentaGuardada("1000000001").Saldo.Should().Be(2_500m);
        CuentaGuardada("1000000004").Saldo.Should().Be(2_200m);
        CuentaGuardada("1000000004").UltimoMovimiento.Should().Be(Hoy.UtcDateTime);
        using var lectura = NuevoScope();
        var guardada = await lectura.ServiceProvider.GetRequiredService<AppDbContext>().Transacciones.SingleAsync();
        guardada.Referencia.Should().Be(hecha.Referencia).And.MatchRegex("^TRF-[0-9A-F]{12}$");
        guardada.Monto.Should().Be(1_000m);
    }

    [Fact]
    public async Task GuardarCambiosAsync_UnaParteFalla_NoSeGuardaNada()
    {
        // Arrange: ya hay una transacción con la referencia "TRF-REPETIDA" y la referencia tiene índice único.
        using (var antes = NuevoScope())
        {
            var db = antes.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Transacciones.Add(new Transaccion { Referencia = "TRF-REPETIDA", CuentaOrigenId = 1, CuentaDestinoId = 2, Monto = 10m, Fecha = Hoy.UtcDateTime });
            await db.SaveChangesAsync();
        }

        using var scope = NuevoScope();
        var unidad = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var ana = (await unidad.Cuentas.ObtenerPorNumeroAsync("1000000001"))!;
        var jose = (await unidad.Cuentas.ObtenerPorNumeroAsync("1000000004"))!;
        ana.Saldo -= 500m;
        jose.Saldo += 500m;
        unidad.Transacciones.Agregar(new Transaccion { Referencia = "TRF-REPETIDA", CuentaOrigenId = ana.Id, CuentaDestinoId = jose.Id, Monto = 500m, Fecha = Hoy.UtcDateTime });

        // Act
        var guardar = () => unidad.GuardarCambiosAsync();

        // Assert: falló el INSERT de la transacción y tampoco quedaron los dos UPDATE de los saldos.
        await guardar.Should().ThrowAsync<DbUpdateException>();
        CuentaGuardada("1000000001").Saldo.Should().Be(3_500m);
        CuentaGuardada("1000000004").Saldo.Should().Be(1_200m);
    }

    [Fact]
    public async Task TransferirAsync_SaldoInsuficiente_LanzaErrorYNoCambiaNada()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Act
        var transferir = () => servicio.TransferirAsync("1000000004", "1000000001", 5_000m);

        // Assert
        await transferir.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Saldo insuficiente en la cuenta 1000000004. Disponible: 1,200.00, solicitado: 5,000.00.");
        CuentaGuardada("1000000004").Saldo.Should().Be(1_200m);
    }

    [Fact]
    public async Task TransferirAsync_CuentaDestinoInactiva_LanzaError()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Act
        var transferir = () => servicio.TransferirAsync("1000000003", "1000000005", 100m);

        // Assert
        await transferir.Should().ThrowAsync<InvalidOperationException>().WithMessage("Las dos cuentas tienen que estar activas.");
    }

    [Fact]
    public async Task TransferirAsync_CuentaQueNoExiste_LanzaKeyNotFound()
    {
        // Arrange
        using var scope = NuevoScope();
        var servicio = scope.ServiceProvider.GetRequiredService<TransferenciaService>();

        // Act
        var transferir = () => servicio.TransferirAsync("1000000003", "9999999999", 100m);

        // Assert
        await transferir.Should().ThrowAsync<KeyNotFoundException>().WithMessage("No existe la cuenta 9999999999.");
    }
}
