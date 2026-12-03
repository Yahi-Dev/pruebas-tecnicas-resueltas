// PARA USAR ESTE ARCHIVO
// Qué hace: guarda en la tabla Ejecuciones cada corrida de un proceso (inicio, fin, cuántos procesó y el error si
//           falló). Es lo que se mira para saber si el proceso de anoche corrió.
// Dónde va: Procesos/
// Qué registrar: builder.Services.AddSingleton<RegistroEjecuciones>().

using Procesos.Api.Datos;

namespace Procesos.Api.Procesos;

public class RegistroEjecuciones(IServiceScopeFactory scopes, TimeProvider reloj, ILogger<RegistroEjecuciones> logger)
{
    public async Task RegistrarAsync(string proceso, DateTimeOffset inicio, int procesados, Exception? error)
    {
        try
        {
            // Scope y DbContext nuevos: si la ejecución falló, su DbContext puede tener cambios a medias que no se
            // deben guardar junto con este registro.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Ejecuciones.Add(new EjecucionProceso
            {
                Proceso = proceso,
                Inicio = inicio,
                Fin = reloj.GetUtcNow(),
                Exitosa = error is null,
                Procesados = procesados,
                Error = error?.Message
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Si la base está caída, el registro tampoco se puede guardar: queda en el log y el proceso sigue vivo.
            logger.LogWarning(ex, "No se pudo guardar la ejecución de {Proceso}.", proceso);
        }
    }
}
