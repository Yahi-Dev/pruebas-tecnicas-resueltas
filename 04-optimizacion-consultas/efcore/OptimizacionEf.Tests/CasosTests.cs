// Los tests corren con SQLite en memoria (no necesitan SQL Server): comprueban que cada versión optimizada
// devuelve LO MISMO que la lenta y, con el contador de comandos, cuántos viajes a la base hace cada una.

using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OptimizacionEf;
using OptimizacionEf.Modelo;

namespace OptimizacionEf.Tests;

public class CasosTests : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly ContadorDeComandos _contador = new();
    private readonly DbContextOptions<BancoContext> _opciones;

    public CasosTests()
    {
        // OJO: con SQLite en memoria la base vive mientras la conexión esté abierta: se abre una y se comparte.
        _conexion.Open();
        _opciones = new DbContextOptionsBuilder<BancoContext>()
            .UseSqlite(_conexion)
            .AddInterceptors(_contador)
            .Options;

        using var db = new BancoContextSqlite(_opciones);
        db.Database.EnsureCreated();
        Cargar(db);
    }

    private BancoContext Db() => new BancoContextSqlite(_opciones);

    // 10 clientes, 2 cuentas cada uno (la impar AHORRO, la par CORRIENTE), 5 movimientos por cuenta;
    // los movimientos impares son transferencias a la cuenta siguiente.
    private static void Cargar(BancoContext db)
    {
        var inicio = new DateTime(2026, 1, 1);
        for (var i = 1; i <= 10; i++)
        {
            var cliente = new Cliente
            {
                Documento = $"001{i:D8}", Nombre = $"Cliente {i:D2}", Ciudad = "Santo Domingo", FechaRegistro = inicio
            };
            for (var j = 1; j <= 2; j++)
                cliente.Cuentas.Add(new Cuenta
                {
                    NumeroCuenta = $"10000{i:D3}{j:D2}", Tipo = j == 1 ? "AHORRO" : "CORRIENTE", Moneda = "DOP",
                    Saldo = 1000m * i + j, FechaApertura = inicio
                });
            db.Clientes.Add(cliente);
        }
        db.SaveChanges();

        var cuentas = db.Cuentas.OrderBy(c => c.CuentaId).ToList();
        foreach (var cuenta in cuentas)
            for (var k = 1; k <= 5; k++)
                db.Transacciones.Add(new Transaccion
                {
                    CuentaId = cuenta.CuentaId,
                    CuentaDestinoId = k % 2 == 1 ? cuentas[cuenta.CuentaId % cuentas.Count].CuentaId : null,
                    Tipo = k % 2 == 1 ? "TRANSFERENCIA" : "DEPOSITO",
                    Monto = 100m * k,
                    Fecha = inicio.AddDays(k),
                    Descripcion = $"Movimiento {k}"
                });
        db.SaveChanges();
    }

    [Fact]
    public async Task NMasUno_LaLentaHaceUnaConsultaPorCliente_LaProyeccionHaceUna()
    {
        _contador.Reiniciar();
        var lenta = await Casos.NMasUnoLenta(Db(), 10);
        var comandosLenta = _contador.Comandos;

        _contador.Reiniciar();
        var optimizada = await Casos.NMasUnoProyeccion(Db(), 10);

        comandosLenta.Should().Be(11, "1 para los clientes + 1 por cada uno de los 10");
        _contador.Comandos.Should().Be(1);
        optimizada.Should().BeEquivalentTo(lenta, o => o.WithStrictOrdering());
        (await Casos.NMasUnoInclude(Db(), 10)).Should().BeEquivalentTo(lenta, o => o.WithStrictOrdering());
    }

    [Fact]
    public async Task AsNoTracking_NoDejaEntidadesEnElChangeTracker()
    {
        using var conTracking = Db();
        using var sinTracking = Db();

        var a = await Casos.LeerConTracking(conTracking, 4);
        var b = await Casos.LeerSinTracking(sinTracking, 4);

        a.Should().HaveCount(20);
        conTracking.ChangeTracker.Entries().Should().HaveCount(20);
        sinTracking.ChangeTracker.Entries().Should().BeEmpty();
        b.Select(t => t.TransaccionId).Should().BeEquivalentTo(a.Select(t => t.TransaccionId));
    }

    [Fact]
    public async Task SoloColumnas_DevuelveLosMismosMovimientos()
    {
        var entidades = await Casos.LeerSinTracking(Db(), 4);
        var dtos = await Casos.LeerSoloColumnas(Db(), 4);

        dtos.Should().BeEquivalentTo(entidades.Select(t => new MovimientoDto(t.TransaccionId, t.Fecha, t.Tipo, t.Monto)));
    }

    [Fact]
    public async Task PaginarEnBd_DevuelveLaMismaPaginaQueEnMemoria()
    {
        var enMemoria = await Casos.PaginarEnMemoria(Db(), 2, 3);
        var enBd = await Casos.PaginarEnBd(Db(), 2, 3);

        enBd.Should().HaveCount(3).And.BeEquivalentTo(enMemoria, o => o.WithStrictOrdering());
        Casos.ConsultaPagina(Db(), 2, 3).ToQueryString().Should().Contain("LIMIT").And.Contain("OFFSET");
    }

    [Fact]
    public async Task FiltrarEnBd_EncuentraLaMismaCuentaYElFiltroVaEnElSql()
    {
        var enMemoria = await Casos.FiltrarEnMemoria(Db(), "1000000502");
        var enBd = await Casos.FiltrarEnBd(Db(), "1000000502");

        enBd.Should().NotBeNull();
        enBd!.CuentaId.Should().Be(enMemoria!.CuentaId);
        Db().Cuentas.Where(c => c.NumeroCuenta == "1000000502").ToQueryString().Should().Contain("WHERE");
    }

    [Fact]
    public async Task AsSplitQuery_HaceTresConsultasYTraeLosMismosDatos()
    {
        _contador.Reiniciar();
        var unaConsulta = await Casos.DosColeccionesUnaConsulta(Db(), 6);
        _contador.Comandos.Should().Be(1);

        _contador.Reiniciar();
        var dividida = await Casos.DosColeccionesDividida(Db(), 6);
        _contador.Comandos.Should().Be(3);

        dividida.Select(c => (c.CuentaId, c.Transacciones.Count, c.TransaccionesRecibidas.Count))
            .Should().BeEquivalentTo(unaConsulta.Select(c => (c.CuentaId, c.Transacciones.Count, c.TransaccionesRecibidas.Count)));
        (await Casos.FilasDelProductoCartesiano(Db(), 6)).Should().BeGreaterThan(dividida.Sum(c => c.Transacciones.Count));
    }

    [Fact]
    public async Task ExecuteUpdate_DejaLosMismosSaldosQueSaveChangesConUnSoloComando()
    {
        // Primero la versión lenta dentro de una transacción que se revierte, para tener los saldos esperados.
        List<decimal> esperados;
        await using (var db = Db())
        {
            await using var transaccion = await db.Database.BeginTransactionAsync();
            await Casos.ComisionCargandoEntidades(db, 20);
            esperados = await SaldosAsync(db);
            await transaccion.RollbackAsync();
        }

        _contador.Reiniciar();
        var filas = await Casos.ComisionConExecuteUpdate(Db(), 20);

        filas.Should().Be(10, "solo las cuentas corrientes");
        _contador.Comandos.Should().Be(1);
        (await SaldosAsync(Db())).Should().Equal(esperados);
    }

    [Fact]
    public async Task ExecuteDelete_BorraLasMismasFilasConUnSoloComando()
    {
        var limite = new DateTime(2026, 1, 4);

        _contador.Reiniciar();
        var borradas = await Casos.BorrarConExecuteDelete(Db(), limite);

        borradas.Should().Be(40, "2 movimientos por cuenta antes del día 4");
        _contador.Comandos.Should().Be(1);
        (await Db().Transacciones.CountAsync()).Should().Be(60);
    }

    private static Task<List<decimal>> SaldosAsync(BancoContext db) =>
        db.Cuentas.AsNoTracking().OrderBy(c => c.CuentaId).Select(c => c.Saldo).ToListAsync();

    public void Dispose() => _conexion.Dispose();
}
