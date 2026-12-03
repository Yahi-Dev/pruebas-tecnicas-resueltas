// PARA USAR ESTE ARCHIVO
// Qué hace: DbContext de EF Core con la tabla Clientes: largos, requeridos e índice único en Cedula.
// Dónde va: Data/
// Depende de: Models/Cliente.cs y los paquetes Microsoft.EntityFrameworkCore.Sqlite / .SqlServer 8.0.34.
// Registrar: builder.Services.AddDbContext<AppDbContext>(...) en Program.cs (PASO 1).

using ClientesMvc.Models;
using Microsoft.EntityFrameworkCore;

namespace ClientesMvc.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // CAMBIA AQUÍ: un DbSet por entidad.
    public DbSet<Cliente> Clientes => Set<Cliente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(cliente =>
        {
            cliente.Property(c => c.Nombre).HasMaxLength(60).IsRequired();
            cliente.Property(c => c.Apellido).HasMaxLength(60).IsRequired();
            cliente.Property(c => c.Cedula).HasMaxLength(11).IsRequired();
            cliente.Property(c => c.Email).HasMaxLength(100).IsRequired();
            cliente.Property(c => c.Telefono).HasMaxLength(20);

            // OJO: el controller ya revisa la cédula duplicada (mensaje claro en el formulario); el índice único
            // es la última defensa si dos personas guardan la misma cédula al mismo tiempo.
            cliente.HasIndex(c => c.Cedula).IsUnique();
        });
    }
}
