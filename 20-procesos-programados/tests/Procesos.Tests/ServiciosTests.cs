// PARA USAR ESTE ARCHIVO
// Qué hace: tests de la lógica de los dos procesos (intereses y préstamos vencidos) con un reloj fijo y SQLite en
//           memoria: cálculo, redondeo, idempotencia (correr dos veces no duplica nada) y el cambio de día.
// Dónde va: tests/Procesos.Tests/

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;
using Procesos.Api.Procesos;

namespace Procesos.Tests;

public sealed class ServiciosTests : IDisposable
{
    private static readonly DateOnly Hoy = new(2026, 12, 3);
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
    private readonly BaseDePrueba _base = new(Hoy);

    public void Dispose() => _base.Dispose();

    private async Task<int> AplicarInteresesAsync()
    {
        await using var db = _base.Crear();
        return await new CalculadoraIntereses(db, _reloj).AplicarInteresesDelDiaAsync(CancellationToken.None);
    }

    private async Task<int> MarcarVencidosAsync()
    {
        await using var db = _base.Crear();
        return await new ServicioPrestamos(db, _reloj).MarcarVencidosAsync(CancellationToken.None);
    }

    private async Task<Dictionary<string, decimal>> SaldosAsync()
    {
        await using var db = _base.Crear();
        return await db.Cuentas.ToDictionaryAsync(c => c.Numero, c => c.Saldo);
    }

    private async Task<Dictionary<string, EstadoPrestamo>> EstadosAsync()
    {
        await using var db = _base.Crear();
        return await db.Prestamos.ToDictionaryAsync(p => p.Numero, p => p.Estado);
    }

    [Fact]
    public async Task AplicarInteresesDelDia_CuentasActivasConSaldo_SumaElInteresDiarioRedondeado()
    {
        var aplicadas = await AplicarInteresesAsync();

        aplicadas.Should().Be(2);
        var saldos = await SaldosAsync();
        saldos["2000000001"].Should().Be(100_006.85m);   // 100,000 × 2.5 % / 365 = 6.8493... → 6.85
        saldos["2000000002"].Should().Be(50_004.11m);    // 50,000 × 3 % / 365 = 4.1095... → 4.11
        saldos["2000000003"].Should().Be(0m);            // sin saldo
        saldos["2000000004"].Should().Be(20_000m);       // inactiva
    }

    [Fact]
    public async Task AplicarInteresesDelDia_DosVecesElMismoDia_NoPagaDosVeces()
    {
        await AplicarInteresesAsync();

        var segundaVez = await AplicarInteresesAsync();

        segundaVez.Should().Be(0);
        (await SaldosAsync())["2000000001"].Should().Be(100_006.85m);
        await using var db = _base.Crear();
        (await db.InteresesAplicados.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task AplicarInteresesDelDia_AlDiaSiguiente_CalculaSobreElSaldoNuevo()
    {
        await AplicarInteresesAsync();
        _reloj.Avanzar(TimeSpan.FromDays(1));

        var aplicadas = await AplicarInteresesAsync();

        aplicadas.Should().Be(2);
        (await SaldosAsync())["2000000001"].Should().Be(100_013.70m);   // 100,006.85 × 2.5 % / 365 = 6.8498... → 6.85
    }

    [Fact]
    public async Task InteresAplicado_MismaCuentaYMismoDia_LaBaseRechazaElSegundo()
    {
        await using var db = _base.Crear();
        db.InteresesAplicados.Add(new InteresAplicado { CuentaId = 1, Fecha = Hoy, Monto = 1m });
        db.InteresesAplicados.Add(new InteresAplicado { CuentaId = 1, Fecha = Hoy, Monto = 1m });

        var accion = () => db.SaveChangesAsync();

        // Es lo que protege si dos servidores corren el proceso a la vez: el segundo falla en vez de pagar otra vez.
        await accion.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task MarcarVencidos_VigentesConFechaPasadaYSaldo_PasanAVencido()
    {
        var marcados = await MarcarVencidosAsync();

        marcados.Should().Be(2);
        (await EstadosAsync()).Should().BeEquivalentTo(new Dictionary<string, EstadoPrestamo>
        {
            ["P-0001"] = EstadoPrestamo.Vencido,   // venció ayer
            ["P-0002"] = EstadoPrestamo.Vigente,   // vence en 15 días
            ["P-0003"] = EstadoPrestamo.Pagado,    // vencido por fecha, pero pagado
            ["P-0004"] = EstadoPrestamo.Vencido    // 45 días de atraso
        });
    }

    [Fact]
    public async Task MarcarVencidos_DosVeces_LaSegundaNoMarcaNada()
    {
        await MarcarVencidosAsync();

        (await MarcarVencidosAsync()).Should().Be(0);
    }

    [Fact]
    public async Task MarcarVencidos_VenceHoy_TodaviaNoEstaVencido()
    {
        await using (var db = _base.Crear())
        {
            db.Prestamos.Add(new Prestamo { Numero = "P-0005", Cliente = "Yolanda Núñez", SaldoPendiente = 10_000m, FechaVencimiento = Hoy });
            await db.SaveChangesAsync();
        }

        await MarcarVencidosAsync();

        (await EstadosAsync())["P-0005"].Should().Be(EstadoPrestamo.Vigente);
    }
}
