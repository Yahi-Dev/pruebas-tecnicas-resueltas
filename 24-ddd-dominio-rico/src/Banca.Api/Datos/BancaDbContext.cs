// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext, y el lugar donde se publican los domain events: junta los eventos de los agregados que
//           se van a guardar, guarda, y recién ahí los publica. Si el guardado falla, no se publica nada.
// Dónde va: Banca.Api/Datos/
// Depende de: DespachadorDeEventos (registrado en Program.cs).
// OJO: solo SaveChangesAsync publica. Un SaveChanges() sin Async guarda pero no avisa a nadie.

using Banca.Api.Eventos;
using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace Banca.Api.Datos;

public class BancaDbContext(DbContextOptions<BancaDbContext> options, DespachadorDeEventos despachador) : DbContext(options)
{
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BancaDbContext).Assembly);

    // Este overload es el que terminan llamando los dos SaveChangesAsync.
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        // PASO 1: los eventos de los agregados que se van a guardar (en una transferencia, de las dos cuentas).
        var agregados = ChangeTracker.Entries<RaizDeAgregado>()
            .Select(e => e.Entity)
            .Where(a => a.Eventos.Count > 0)
            .ToList();
        var eventos = agregados.SelectMany(a => a.Eventos).ToList();

        // PASO 2: guardar. Si falla (por ejemplo, un número de cuenta repetido), lanza y los eventos no salen.
        var filas = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        // PASO 3: ya son hechos: se limpian (para no publicarlos dos veces) y se publican.
        agregados.ForEach(a => a.LimpiarEventos());
        await despachador.PublicarAsync(eventos, cancellationToken);
        return filas;
    }
}
