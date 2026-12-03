// PARA USAR ESTE ARCHIVO
// Qué hace: prueba lo que el dominio no puede probar solo: que EF Core guarda y lee Dinero tal cual, y que los domain
//           events salen DESPUÉS de guardar (y no salen si el guardado falla).
// Cómo: SQLite en memoria con la conexión abierta durante el test, y un DbContext nuevo para leer (sin lo que ya
//       tiene en memoria el que guardó).

using Banca.Api.Datos;
using Banca.Api.Eventos;
using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Banca.Tests.Datos;

public sealed class PersistenciaTests : IDisposable
{
    private static readonly DateTime Hoy = new(2026, 12, 3, 14, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly CapturaDeEventos _captura = new();

    public PersistenciaTests()
    {
        _conexion.Open();
        using var db = NuevoContexto();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _conexion.Dispose();

    private BancaDbContext NuevoContexto(params IManejadorDeEvento[] otrosManejadores) =>
        new(new DbContextOptionsBuilder<BancaDbContext>().UseSqlite(_conexion).Options,
            new DespachadorDeEventos([.. otrosManejadores, _captura], NullLogger<DespachadorDeEventos>.Instance));

    private static Dinero Pesos(decimal monto) => Dinero.De(monto, Moneda.DOP);

    [Fact]
    public async Task GuardarYLeer_Dinero_VuelveConElMismoValor()
    {
        // Arrange
        var cuenta = Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, Hoy);
        cuenta.Depositar(Pesos(25_000.50m), Hoy);
        cuenta.Retirar(Pesos(500m), Hoy);
        await using (var db = NuevoContexto())
        {
            db.Cuentas.Add(cuenta);
            await db.SaveChangesAsync();
        }

        // Act
        await using var lectura = NuevoContexto();
        var leida = await lectura.Cuentas.Include(c => c.Movimientos).SingleAsync(c => c.Numero == "1000000001");

        // Assert
        leida.Saldo.Should().Be(Pesos(24_500.50m));
        var movimientos = leida.Movimientos.OrderBy(m => m.Id).ToList();
        movimientos.Select(m => m.Monto).Should().Equal(Pesos(25_000.50m), Pesos(500m));
        movimientos[^1].SaldoDespues.Should().Be(Pesos(24_500.50m));
    }

    [Fact]
    public void Modelo_Dinero_SeGuardaComoColumnasDeLaTablaDelDueno()
    {
        // Act
        using var db = NuevoContexto();
        var script = db.Database.GenerateCreateScript();

        // Assert
        script.Should().Contain("\"Saldo_Monto\"").And.Contain("\"Saldo_Moneda\"")
            .And.Contain("\"SaldoDespues_Monto\"")
            .And.NotContain("CREATE TABLE \"Dinero\"");
    }

    [Fact]
    public void Modelo_MovimientoSinCuenta_NoSePuedeGuardar()
    {
        // Act
        using var db = NuevoContexto();
        var script = db.Database.GenerateCreateScript();

        // Assert: la shadow FK es obligatoria y borra en cascada
        script.Should().Contain("\"CuentaId\" INTEGER NOT NULL").And.Contain("ON DELETE CASCADE");
    }

    [Fact]
    public async Task SaveChangesAsync_ConEventos_LosPublicaConLaCuentaYaGuardadaYLosLimpia()
    {
        // Arrange
        var cuenta = Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, Hoy);
        cuenta.Depositar(Pesos(1_000m), Hoy);
        var mirador = new CuentasEnLaBaseAlRecibir(_conexion);
        await using var db = NuevoContexto(mirador);
        db.Cuentas.Add(cuenta);

        // Act
        await db.SaveChangesAsync();

        // Assert
        _captura.Recibidos.Select(e => e.GetType()).Should().Equal(typeof(CuentaAbierta), typeof(DineroDepositado));
        mirador.Cuentas.Should().Be(1, "cuando llega el evento, la cuenta ya está en la tabla");
        cuenta.Eventos.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_QueFalla_NoPublicaNingunEvento()
    {
        // Arrange: dos cuentas con el mismo número; el índice único las rechaza
        await using var db = NuevoContexto();
        db.Cuentas.Add(Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, Hoy));
        db.Cuentas.Add(Cuenta.Abrir("1000000001", "Luis Rodríguez", Moneda.DOP, Hoy));

        // Act
        var guardar = () => db.SaveChangesAsync();

        // Assert
        await guardar.Should().ThrowAsync<DbUpdateException>();
        _captura.Recibidos.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_ManejadorQueFalla_NoFrenaALosDemasNiDeshaceElGuardado()
    {
        // Arrange
        await using var db = NuevoContexto(new ManejadorQueFalla());
        db.Cuentas.Add(Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, Hoy));

        // Act
        var filas = await db.SaveChangesAsync();

        // Assert
        filas.Should().Be(1);
        _captura.Recibidos.Should().ContainSingle().Which.Should().BeOfType<CuentaAbierta>();
    }

    [Fact]
    public async Task Transferir_ConUnSoloSaveChanges_GuardaLasDosCuentasYPublicaUnEvento()
    {
        // Arrange
        await using (var db = NuevoContexto())
        {
            var ana = Cuenta.Abrir("1000000001", "Ana Martínez", Moneda.DOP, Hoy);
            ana.Depositar(Pesos(25_000m), Hoy);
            db.Cuentas.AddRange(ana, Cuenta.Abrir("1000000002", "Luis Rodríguez", Moneda.DOP, Hoy));
            await db.SaveChangesAsync();
        }
        _captura.Recibidos.Clear();

        // Act
        await using (var db = NuevoContexto())
        {
            var ana = await db.Cuentas.SingleAsync(c => c.Numero == "1000000001");
            var luis = await db.Cuentas.SingleAsync(c => c.Numero == "1000000002");
            ana.Transferir(luis, Pesos(5_000m), Hoy);
            await db.SaveChangesAsync();
        }

        // Assert
        await using var lectura = NuevoContexto();
        var cuentas = await lectura.Cuentas.Include(c => c.Movimientos).OrderBy(c => c.Numero).ToListAsync();
        cuentas.Select(c => c.Saldo).Should().Equal(Pesos(20_000m), Pesos(5_000m));
        cuentas[1].Movimientos.Should().ContainSingle().Which.Tipo.Should().Be(TipoMovimiento.TransferenciaRecibida);
        _captura.Recibidos.Should().ContainSingle().Which.Should().BeOfType<TransferenciaRealizada>();
    }

    // Cuenta las filas de la tabla Cuentas en el momento en que le llega un evento.
    private sealed class CuentasEnLaBaseAlRecibir(SqliteConnection conexion) : IManejadorDeEvento
    {
        public long? Cuentas { get; private set; }

        public async Task ManejarAsync(IEventoDeDominio evento, CancellationToken ct)
        {
            await using var comando = conexion.CreateCommand();
            comando.CommandText = "SELECT COUNT(*) FROM Cuentas";
            Cuentas = (long?)await comando.ExecuteScalarAsync(ct);
        }
    }

    private sealed class ManejadorQueFalla : IManejadorDeEvento
    {
        public Task ManejarAsync(IEventoDeDominio evento, CancellationToken ct) =>
            throw new InvalidOperationException("El servicio de correo no responde.");
    }
}
