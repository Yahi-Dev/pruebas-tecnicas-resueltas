// PARA USAR ESTE ARCHIVO
// Qué hace: ayudantes de los tests: una base SQLite en memoria con los datos de ejemplo y un logger que guarda los
//           mensajes en una lista para poder revisarlos.
// Dónde va: tests/Cuentas.Tests/

using Cuentas.Api.Datos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Cuentas.Tests;

// La base vive mientras la conexión esté abierta: se crea al construir y desaparece en Dispose.
public sealed class BaseDePrueba : IDisposable
{
    public SqliteConnection Conexion { get; } = new("DataSource=:memory:");

    public BaseDePrueba()
    {
        Conexion.Open();
        using var db = Crear();
        db.Database.EnsureCreated();
        AppDbContext.SembrarAsync(db).GetAwaiter().GetResult();
    }

    public AppDbContext Crear() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Conexion).Options);

    public void Dispose() => Conexion.Dispose();
}

// Guarda cada mensaje como "Nivel: texto".
public sealed class LoggerDePrueba(List<string> mensajes) : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (mensajes)
            mensajes.Add($"{logLevel}: {formatter(state, exception)}");
    }

    public void Dispose()
    {
    }
}
