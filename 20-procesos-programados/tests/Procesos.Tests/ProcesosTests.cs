// PARA USAR ESTE ARCHIVO
// Qué hace: tests del "cuándo" y del manejo de errores: el worker sigue vivo después de una ejecución que falla, se
//           apaga por configuración, un BackgroundService sin try/catch tumba la aplicación, y el trabajo de Hangfire
//           relanza el error para que Hangfire lo reintente.
// Dónde va: tests/Procesos.Tests/

using System.Reflection;
using FluentAssertions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Procesos.Api.Datos;
using Procesos.Api.Procesos;

namespace Procesos.Tests;

public sealed class ProcesosTests : IDisposable
{
    private readonly BaseDePrueba _base = new(new DateOnly(2026, 12, 3));

    public void Dispose() => _base.Dispose();

    private sealed class CalculadoraQueFallaLaPrimeraVez : ICalculadoraIntereses
    {
        public int Llamadas;

        public Task<int> AplicarInteresesDelDiaAsync(CancellationToken ct) =>
            Interlocked.Increment(ref Llamadas) == 1
                ? throw new InvalidOperationException("Base no disponible")
                : Task.FromResult(3);
    }

    private sealed class PrestamosQueFalla : IServicioPrestamos
    {
        public Task<int> MarcarVencidosAsync(CancellationToken ct) => throw new TimeoutException("La base no respondió");
    }

    private ServiceProvider Servicios(ICalculadoraIntereses calculadora)
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddSingleton(calculadora);
        servicios.AddDbContext<AppDbContext>(o => o.UseSqlite(_base.Conexion));
        servicios.AddSingleton<RegistroEjecuciones>();
        return servicios.BuildServiceProvider();
    }

    private static InteresesDiariosWorker Worker(ServiceProvider servicios, InteresesOptions opciones) => new(
        servicios.GetRequiredService<IServiceScopeFactory>(),
        Options.Create(opciones),
        servicios.GetRequiredService<RegistroEjecuciones>(),
        TimeProvider.System,
        NullLogger<InteresesDiariosWorker>.Instance);

    private async Task<List<EjecucionProceso>> EjecucionesAsync()
    {
        await using var db = _base.Crear();
        return await db.Ejecuciones.OrderBy(e => e.Id).ToListAsync();
    }

    [Fact]
    public async Task Worker_LaPrimeraEjecucionFalla_SigueCorriendoYRegistraCadaEjecucion()
    {
        var calculadora = new CalculadoraQueFallaLaPrimeraVez();
        await using var servicios = Servicios(calculadora);
        var worker = Worker(servicios, new InteresesOptions { Intervalo = TimeSpan.FromMilliseconds(50) });

        await worker.StartAsync(CancellationToken.None);
        var limite = DateTime.UtcNow.AddSeconds(10);
        while (Volatile.Read(ref calculadora.Llamadas) < 3 && DateTime.UtcNow < limite)
            await Task.Delay(20);
        await worker.StopAsync(CancellationToken.None);

        calculadora.Llamadas.Should().BeGreaterThanOrEqualTo(3);
        worker.ExecuteTask!.IsFaulted.Should().BeFalse();
        var ejecuciones = await EjecucionesAsync();
        ejecuciones[0].Should().Match<EjecucionProceso>(e => !e.Exitosa && e.Error == "Base no disponible");
        ejecuciones.Skip(1).Should().NotBeEmpty().And.OnlyContain(e => e.Exitosa && e.Procesados == 3);
    }

    [Fact]
    public async Task Worker_Deshabilitado_NoEjecutaNada()
    {
        var calculadora = new CalculadoraQueFallaLaPrimeraVez();
        await using var servicios = Servicios(calculadora);
        var worker = Worker(servicios, new InteresesOptions { Habilitado = false });

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!;

        calculadora.Llamadas.Should().Be(0);
    }

    private sealed class ServicioSinTryCatch : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();
            throw new InvalidOperationException("Error sin atrapar");
        }
    }

    [Fact]
    public async Task BackgroundServiceSinTryCatch_UnaExcepcion_ApagaTodaLaAplicacion()
    {
        using var host = Host.CreateDefaultBuilder()
            .ConfigureLogging(l => l.ClearProviders())
            .ConfigureServices(s => s.AddHostedService<ServicioSinTryCatch>())
            .Build();
        var apagando = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

        await host.StartAsync();
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(apagando);
        limite.CancelAfter(TimeSpan.FromSeconds(10));
        await Task.Delay(Timeout.Infinite, limite.Token).ContinueWith(_ => { });
        await host.StopAsync();

        // Es el comportamiento por defecto desde .NET 6 (BackgroundServiceExceptionBehavior.StopHost).
        apagando.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task TrabajoHangfire_ElServicioFalla_RegistraElErrorYLoRelanza()
    {
        await using var servicios = Servicios(new CalculadoraQueFallaLaPrimeraVez());
        var trabajo = new PrestamosVencidosJob(new PrestamosQueFalla(), servicios.GetRequiredService<RegistroEjecuciones>(),
            TimeProvider.System, NullLogger<PrestamosVencidosJob>.Instance);

        var accion = () => trabajo.EjecutarAsync(CancellationToken.None);

        await accion.Should().ThrowAsync<TimeoutException>();   // Hangfire lo ve fallar y lo reintenta
        (await EjecucionesAsync()).Should().ContainSingle()
            .Which.Should().Match<EjecucionProceso>(e => e.Proceso == PrestamosVencidosJob.NombreProceso && !e.Exitosa);
    }

    [Fact]
    public async Task TrabajoHangfire_ConDatos_MarcaLosVencidosYRegistra()
    {
        await using var servicios = Servicios(new CalculadoraQueFallaLaPrimeraVez());
        await using var db = _base.Crear();
        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 3, 0, 5, 0, TimeSpan.Zero));
        var trabajo = new PrestamosVencidosJob(new ServicioPrestamos(db, reloj), servicios.GetRequiredService<RegistroEjecuciones>(),
            reloj, NullLogger<PrestamosVencidosJob>.Instance);

        await trabajo.EjecutarAsync(CancellationToken.None);

        (await EjecucionesAsync()).Should().ContainSingle().Which.Procesados.Should().Be(2);
    }

    [Fact]
    public void TrabajoHangfire_TieneTresReintentosAutomaticos()
    {
        var atributo = typeof(PrestamosVencidosJob).GetMethod(nameof(PrestamosVencidosJob.EjecutarAsync))!
            .GetCustomAttribute<AutomaticRetryAttribute>();

        atributo!.Attempts.Should().Be(3);
    }
}
