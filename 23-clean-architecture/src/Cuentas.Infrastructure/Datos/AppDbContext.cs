// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext de EF Core. Las reglas de cada tabla están en Configuraciones/ (una clase por entidad).
// Dónde va: Cuentas.Infrastructure/Datos/
// Por qué aquí: es un detalle de persistencia. Cambiar SQLite por SQL Server no toca Domain ni Application.

using Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Infrastructure.Datos;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    // Aplica todas las clases IEntityTypeConfiguration<T> de este proyecto.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
