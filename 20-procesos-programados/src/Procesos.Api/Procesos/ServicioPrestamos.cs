// PARA USAR ESTE ARCHIVO
// Qué hace: la lógica del proceso de préstamos vencidos: pasa a "Vencido" los vigentes con saldo cuya fecha de
//           vencimiento ya pasó. Lo ejecuta Hangfire (PrestamosVencidosJob) una vez al día.
// Dónde va: Procesos/
// Depende de: AppDbContext y TimeProvider.

using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;

namespace Procesos.Api.Procesos;

public interface IServicioPrestamos
{
    // Devuelve cuántos préstamos se marcaron como vencidos en esta ejecución.
    Task<int> MarcarVencidosAsync(CancellationToken ct);
}

public class ServicioPrestamos(AppDbContext db, TimeProvider reloj) : IServicioPrestamos
{
    public async Task<int> MarcarVencidosAsync(CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);

        // ExecuteUpdateAsync (EF Core 7+) manda un solo UPDATE ... WHERE a la base, sin cargar los préstamos en memoria.
        // Es idempotente: la segunda vez no encuentra vigentes vencidos y devuelve 0.
        return await db.Prestamos
            .Where(p => p.Estado == EstadoPrestamo.Vigente && p.FechaVencimiento < hoy && p.SaldoPendiente > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Estado, EstadoPrestamo.Vencido), ct);
    }
}
