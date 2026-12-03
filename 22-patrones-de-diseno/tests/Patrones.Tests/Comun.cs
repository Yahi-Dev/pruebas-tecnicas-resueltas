// PARA USAR ESTE ARCHIVO
// Qué hace: lo que comparten los tests. BaseDePrueba arma SQLite en memoria + el MISMO registro de DI que la demo
//           (Registro.AgregarPatrones), siembra las cuentas y carga la tasa del dólar. Cada test tiene su propia base.
// VA CONECTADO CON: src/Patrones/Registro.cs y Datos/AppDbContext.cs (las cuentas sembradas).

using System.Collections.Concurrent;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Patrones.Datos;
using Patrones.Dominio;
using Patrones.Singleton;

namespace Patrones.Tests;

public abstract class BaseDePrueba : IDisposable
{
    protected static readonly DateTimeOffset Hoy = new(2026, 12, 3, 14, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    protected BaseDePrueba()
    {
        _conexion.Open();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(Logs));
        services.AddDbContext<AppDbContext>(opciones => opciones.UseSqlite(_conexion));
        services.AddSingleton<TimeProvider>(new RelojFijo(Hoy));
        services.AgregarPatrones();

        // ValidateScopes + ValidateOnBuild: lo mismo que revisa una API en Development.
        Proveedor = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        using var scope = Proveedor.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
        AppDbContext.Sembrar(db);
        Proveedor.GetRequiredService<TasaDeCambio>().Actualizar(60.00m, DateOnly.FromDateTime(Hoy.UtcDateTime));
    }

    protected ServiceProvider Proveedor { get; }

    protected LoggerDePrueba Logs { get; } = new();

    protected IServiceScope NuevoScope() => Proveedor.CreateScope();

    // Lee con un DbContext nuevo: lo que devuelve es lo que de verdad quedó guardado en la base.
    protected Cuenta CuentaGuardada(string numero)
    {
        using var scope = Proveedor.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AppDbContext>().Cuentas.AsNoTracking().Single(c => c.Numero == numero);
    }

    public void Dispose()
    {
        Proveedor.Dispose();
        _conexion.Dispose();
        GC.SuppressFinalize(this);
    }
}

public sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => ahora;
}

// Guarda cada mensaje como "Nivel: texto" para poder revisarlo en los Assert.
public sealed class LoggerDePrueba : ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Mensajes { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        Mensajes.Enqueue($"{logLevel}: {formatter(state, exception)}");

    public void Dispose()
    {
    }
}
