// PARA USAR ESTE ARCHIVO
// Qué hace: base SQLite en memoria para los tests, con transacciones reales (EF InMemory NO soporta transacciones).
// Dónde va: proyecto de tests.
// Depende de: AppDbContext (proyecto API). SqliteConnection viene con Microsoft.EntityFrameworkCore.Sqlite.
// Uso: private readonly BaseDatosPrueba _bd = new();  y luego  await using var db = _bd.CrearContexto();

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Tests;

public sealed class BaseDatosPrueba : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public BaseDatosPrueba()
    {
        // SIN ESTO NO FUNCIONA: la base en memoria vive solo mientras la conexión esté abierta.
        // Si EF la abre y la cierra por su cuenta, cada contexto ve una base vacía ("no such table: Cuentas").
        _conexion.Open();

        using var db = CrearContexto();
        db.Database.EnsureCreated(); // tablas + semilla: cuenta 1 = 10,000.00 | cuenta 2 = 5,000.00 | cuenta 3 = 0.00
    }

    // Todos los contextos comparten la misma conexión, o sea la misma base: sirve para simular dos usuarios.
    public AppDbContext CrearContexto(params IInterceptor[] interceptores) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_conexion)
            .AddInterceptors(interceptores)
            .Options);

    // Lee con un contexto nuevo para ver lo que de verdad quedó en la base (no lo que hay en memoria).
    public async Task<decimal> SaldoAsync(int cuentaId)
    {
        await using var db = CrearContexto();
        return (await db.Cuentas.SingleAsync(c => c.Id == cuentaId)).Saldo;
    }

    public async Task<int> ContarMovimientosAsync()
    {
        await using var db = CrearContexto();
        return await db.Movimientos.CountAsync();
    }

    public void Dispose() => _conexion.Dispose();
}
