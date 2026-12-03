// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext (SQLite) y los datos de ejemplo, con fechas relativas a hoy para que siempre haya préstamos
//           por vencer y vencidos.
// Dónde va: Datos/
// Depende de: Microsoft.EntityFrameworkCore.Sqlite 8.0.34 y Modelos.cs.

using Microsoft.EntityFrameworkCore;

namespace Procesos.Api.Datos;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CuentaAhorro> Cuentas => Set<CuentaAhorro>();
    public DbSet<InteresAplicado> InteresesAplicados => Set<InteresAplicado>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();
    public DbSet<EjecucionProceso> Ejecuciones => Set<EjecucionProceso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CuentaAhorro>().Property(c => c.Saldo).HasPrecision(18, 2);
        modelBuilder.Entity<CuentaAhorro>().Property(c => c.TasaAnual).HasPrecision(5, 2);

        // SIN ESTO NO FUNCIONA la protección contra pagar dos veces: es la base la que rechaza el segundo registro.
        modelBuilder.Entity<InteresAplicado>().HasIndex(i => new { i.CuentaId, i.Fecha }).IsUnique();
        modelBuilder.Entity<InteresAplicado>().Property(i => i.Monto).HasPrecision(18, 2);

        modelBuilder.Entity<Prestamo>().Property(p => p.SaldoPendiente).HasPrecision(18, 2);
        modelBuilder.Entity<Prestamo>().Property(p => p.Estado).HasConversion<string>().HasMaxLength(10);
    }

    // CAMBIA AQUÍ: los datos de ejemplo.
    public static async Task SembrarAsync(AppDbContext db, DateOnly hoy)
    {
        if (await db.Cuentas.AnyAsync())
            return;

        db.Cuentas.AddRange(
            new CuentaAhorro { Numero = "2000000001", Titular = "Ana Martínez", Saldo = 100_000m, TasaAnual = 2.50m },
            new CuentaAhorro { Numero = "2000000002", Titular = "Luis Rodríguez", Saldo = 50_000m, TasaAnual = 3.00m },
            new CuentaAhorro { Numero = "2000000003", Titular = "Carmen Peña", Saldo = 0m, TasaAnual = 2.50m },
            new CuentaAhorro { Numero = "2000000004", Titular = "José Fernández", Saldo = 20_000m, TasaAnual = 2.50m, Activa = false });

        db.Prestamos.AddRange(
            new Prestamo { Numero = "P-0001", Cliente = "María Gómez", SaldoPendiente = 150_000m, FechaVencimiento = hoy.AddDays(-1) },
            new Prestamo { Numero = "P-0002", Cliente = "Rosa Castillo", SaldoPendiente = 80_000m, FechaVencimiento = hoy.AddDays(15) },
            new Prestamo { Numero = "P-0003", Cliente = "Juan Pérez", SaldoPendiente = 0m, FechaVencimiento = hoy.AddDays(-10), Estado = EstadoPrestamo.Pagado },
            new Prestamo { Numero = "P-0004", Cliente = "Pedro Almonte", SaldoPendiente = 25_000m, FechaVencimiento = hoy.AddDays(-45) });

        await db.SaveChangesAsync();
    }
}
