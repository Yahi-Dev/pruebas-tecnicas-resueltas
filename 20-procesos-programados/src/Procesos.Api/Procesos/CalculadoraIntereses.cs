// PARA USAR ESTE ARCHIVO
// Qué hace: la lógica del proceso de intereses diarios, separada del "cuándo" (InteresesDiariosWorker). Así se prueba
//           sin esperar a que pase el tiempo y se puede llamar también desde un endpoint o desde Hangfire.
// Dónde va: Procesos/
// Depende de: AppDbContext y TimeProvider (registrado como TimeProvider.System; en los tests, un reloj fijo).

using Microsoft.EntityFrameworkCore;
using Procesos.Api.Datos;

namespace Procesos.Api.Procesos;

public interface ICalculadoraIntereses
{
    // Devuelve a cuántas cuentas se les aplicó interés hoy (0 si ya se había aplicado).
    Task<int> AplicarInteresesDelDiaAsync(CancellationToken ct);
}

public class CalculadoraIntereses(AppDbContext db, TimeProvider reloj) : ICalculadoraIntereses
{
    public async Task<int> AplicarInteresesDelDiaAsync(CancellationToken ct)
    {
        // OJO: "hoy" sale de la hora local del servidor. Si el servidor está en UTC, a las 8 p. m. de Santo Domingo
        //      ya es mañana: en producción, convierte con TimeZoneInfo a la zona del banco.
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);

        // PASO 1: solo las cuentas activas con saldo que todavía no tienen el interés de hoy. Si el proceso se cae a la
        // mitad o corre dos veces, la segunda vez sigue donde quedó y no paga dos veces.
        var pendientes = await db.Cuentas
            .Where(c => c.Activa && c.Saldo > 0m && !db.InteresesAplicados.Any(i => i.CuentaId == c.Id && i.Fecha == hoy))
            .ToListAsync(ct);

        var aplicadas = 0;
        foreach (var cuenta in pendientes)
        {
            // PASO 2: interés diario = saldo × tasa anual / 365, redondeado a centavos.
            var interes = Math.Round(cuenta.Saldo * cuenta.TasaAnual / 100m / 365m, 2, MidpointRounding.AwayFromZero);
            if (interes <= 0m)
                continue;

            cuenta.Saldo += interes;
            db.InteresesAplicados.Add(new InteresAplicado { CuentaId = cuenta.Id, Fecha = hoy, Monto = interes });
            aplicadas++;
        }

        // PASO 3: un solo SaveChanges = una transacción: se aplican todos o ninguno.
        // OJO: con millones de cuentas, hazlo por lotes (por ejemplo de 1,000) con un SaveChanges por lote.
        await db.SaveChangesAsync(ct);
        return aplicadas;
    }
}
