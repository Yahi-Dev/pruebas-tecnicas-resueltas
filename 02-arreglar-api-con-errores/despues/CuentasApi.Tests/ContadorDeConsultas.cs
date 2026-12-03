// PARA USAR ESTE ARCHIVO
// Qué hace: interceptor de EF Core que cuenta cuántas consultas (lecturas) se mandan a la BD. Sirve para probar que no hay N+1.
// Dónde va: proyecto de tests.
// Depende de: Microsoft.EntityFrameworkCore (DbCommandInterceptor).
// Registrar: options.UseSqlite(...).AddInterceptors(contador) en CuentasApiFactory.

using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CuentasApi.Tests;

public class ContadorDeConsultas : DbCommandInterceptor
{
    private int _total;

    public int Total => Volatile.Read(ref _total);

    // OJO: llama a Reiniciar() justo antes del endpoint que quieres medir (EnsureCreated y otros tests también suman).
    public void Reiniciar() => Interlocked.Exchange(ref _total, 0);

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Interlocked.Increment(ref _total);
        return base.ReaderExecuting(command, eventData, result);
    }

    // SIN ESTO NO FUNCIONA: EF usa la versión async cuando el código hace ToListAsync/FirstOrDefaultAsync.
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _total);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }
}
