// PARA USAR ESTE ARCHIVO
// Qué hace: base SQLite en memoria para los tests unitarios del servicio (una base nueva y vacía por test).
// Dónde va: proyecto de tests, Ayudas/
// Uso: private readonly BaseDeDatosEnMemoria _bd = new();  y en Dispose(): _bd.Dispose();
//      El servicio recibe _bd.Contexto; los datos se siembran y se revisan con contextos aparte.
// SIN ESTO NO FUNCIONA: la conexión tiene que seguir abierta mientras dure el test. Si se cierra (o si se usa
//   la cadena "DataSource=:memory:" en vez de la conexión), cada apertura ve una base vacía y sale
//   "SQLite Error 1: 'no such table: Cuentas'".
// OJO: por qué no EF InMemory: no tiene transacciones ni SQL crudo, no valida claves foráneas y deja pasar
//      consultas que en una base real fallan (como el Sum de decimal en SQLite).

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Domain;
using Transferencias.Api.Infrastructure;

namespace Transferencias.Tests.Ayudas;

public sealed class BaseDeDatosEnMemoria : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    public BaseDeDatosEnMemoria()
    {
        _conexion.Open();
        Contexto = CrearContexto();
        Contexto.Database.EnsureCreated();
    }

    // El contexto que se le pasa al servicio que se prueba.
    public AppDbContext Contexto { get; }

    public AppDbContext CrearContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

    // Siembra con un contexto aparte: el servicio lee de la base, no de entidades que ya tenga en memoria.
    public async Task GuardarAsync(params object[] entidades)
    {
        await using var contexto = CrearContexto();
        contexto.AddRange(entidades);
        await contexto.SaveChangesAsync();
    }

    // Revisa lo que quedó guardado de verdad (otro contexto = sin la caché del que usó el servicio).
    public async Task<decimal> SaldoDeAsync(int cuentaId)
    {
        await using var contexto = CrearContexto();
        return (await contexto.Cuentas.SingleAsync(c => c.Id == cuentaId)).Saldo;
    }

    public async Task<List<Transferencia>> TransferenciasAsync()
    {
        await using var contexto = CrearContexto();
        return await contexto.Transferencias.OrderBy(t => t.Id).ToListAsync();
    }

    public void Dispose()
    {
        Contexto.Dispose();
        _conexion.Dispose();
    }
}
