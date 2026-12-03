// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext de EF Core: un DbSet por tabla y la configuración del modelo.
// Dónde va: src/Infrastructure/Persistence/
// Depende de: las entidades de Domain y las clases de Persistence/Configurations.
// Registrar: builder.Services.AddDbContext<AppDbContext>(...) en Program.cs (ya está, con el switch de proveedor).

using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // CAMBIA AQUÍ: un DbSet por entidad. Si falta, sale "Cannot create a DbSet for 'X' because this type is not included in the model".
    public DbSet<Producto> Productos => Set<Producto>();
    // NUEVA-ENTIDAD: DbSet (nueva-entidad.ps1 agrega los DbSet arriba de esta línea; no la borres)

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // VA CONECTADO CON: Persistence/Configurations/*Configuration.cs. Aplica todas las configuraciones
        // de este proyecto, así no hay que tocar este método por cada entidad nueva.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
