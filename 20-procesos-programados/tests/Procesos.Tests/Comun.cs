// PARA USAR ESTE ARCHIVO
// Qué hace: ayudantes de los tests: un reloj que se controla a mano (para probar "hoy" y "mañana" sin esperar) y una
//           base SQLite en memoria con el esquema y los datos de ejemplo.
// Dónde va: tests/Procesos.Tests/

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;

namespace Procesos.Tests;

// TimeProvider (.NET 8) es la forma de que "ahora" sea inyectable: en la app es TimeProvider.System.
public sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    private DateTimeOffset _ahora = ahora;

    public override DateTimeOffset GetUtcNow() => _ahora;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
}

// La base vive mientras la conexión esté abierta: se crea al construir y desaparece en Dispose.
public sealed class BaseDePrueba : IDisposable
{
    public SqliteConnection Conexion { get; } = new("DataSource=:memory:");

    public BaseDePrueba(DateOnly hoy)
    {
        Conexion.Open();
        using var db = Crear();
        db.Database.EnsureCreated();
        AppDbContext.SembrarAsync(db, hoy).GetAwaiter().GetResult();
    }

    public AppDbContext Crear() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Conexion).Options);

    public void Dispose() => Conexion.Dispose();
}
