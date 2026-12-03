// PARA USAR ESTE ARCHIVO
// Qué hace: tests del pipeline de MediatR armado igual que en Program.cs, pero sin HTTP: un Command inválido no
//           llega al handler, el log registra Commands y Queries, y un error inesperado se registra y se relanza.
// Dónde va: tests/Cuentas.Tests/

using Cuentas.Api.Comun;
using Cuentas.Api.Cuentas;
using Cuentas.Api.Datos;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cuentas.Tests;

public sealed class PipelineTests : IDisposable
{
    private readonly BaseDePrueba _base = new();
    private readonly List<string> _logs = [];

    public void Dispose() => _base.Dispose();

    // VA CONECTADO CON: Program.cs (PASO 1 y PASO 2). Mismo registro, con la base en memoria.
    private ServiceProvider Servicios()
    {
        var servicios = new ServiceCollection();
        servicios.AddLogging(l => l.AddProvider(new LoggerDePrueba(_logs)));
        servicios.AddDbContext<AppDbContext>(o => o.UseSqlite(_base.Conexion));
        servicios.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<Program>();
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        servicios.AddValidatorsFromAssemblyContaining<Program>();
        return servicios.BuildServiceProvider();
    }

    [Fact]
    public async Task Send_CommandInvalido_LaValidacionLoDetieneYElHandlerNoCorre()
    {
        await using var servicios = Servicios();
        await using var scope = servicios.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        var accion = () => mediator.Send(new AbrirCuentaCommand("", TipoCuenta.Corriente, 10m));

        var error = await accion.Should().ThrowAsync<ValidationException>();
        error.Which.Errors.Select(e => e.PropertyName).Should().BeEquivalentTo("Titular", "DepositoInicial");
        await using var db = _base.Crear();
        (await db.Cuentas.CountAsync()).Should().Be(3);   // el handler no corrió: no se guardó nada
        _logs.Should().Contain(l => l.StartsWith("Warning: Command AbrirCuentaCommand rechazado") && l.EndsWith("datos inválidos en Titular, DepositoInicial"));
    }

    [Fact]
    public async Task Send_QueryValida_DevuelveElResultadoYQuedaEnElLog()
    {
        await using var servicios = Servicios();
        await using var scope = servicios.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<ISender>();

        var detalle = await mediator.Send(new ObtenerCuentaQuery(1));

        detalle.Numero.Should().Be("1000000001");
        _logs.Should().Contain(l => l.StartsWith("Information: Query ObtenerCuentaQuery terminó en"));
    }

    [Fact]
    public async Task LoggingBehavior_ErrorInesperado_LoRegistraComoErrorYLoRelanza()
    {
        using var fabrica = LoggerFactory.Create(l => l.AddProvider(new LoggerDePrueba(_logs)));
        var behavior = new LoggingBehavior<ObtenerCuentaQuery, CuentaDetalleDto>(
            fabrica.CreateLogger<LoggingBehavior<ObtenerCuentaQuery, CuentaDetalleDto>>());
        RequestHandlerDelegate<CuentaDetalleDto> siguiente = _ => throw new TimeoutException("La base no respondió");

        var accion = () => behavior.Handle(new ObtenerCuentaQuery(1), siguiente, CancellationToken.None);

        await accion.Should().ThrowAsync<TimeoutException>();
        _logs.Should().ContainSingle(l => l.StartsWith("Error: Query ObtenerCuentaQuery falló"));
    }

    [Fact]
    public async Task ValidationBehavior_SinValidadores_LlamaAlHandler()
    {
        var behavior = new ValidationBehavior<ObtenerCuentaQuery, string>([]);
        var llamado = false;

        var respuesta = await behavior.Handle(new ObtenerCuentaQuery(1), _ => { llamado = true; return Task.FromResult("ok"); }, CancellationToken.None);

        respuesta.Should().Be("ok");
        llamado.Should().BeTrue();
    }
}
