// PARA USAR ESTE ARCHIVO
// Qué hace: DbContext con Cuentas y Transferencias (saldo y montos con 2 decimales, número de cuenta único).
// Dónde va: Infrastructure/
// Registrar: builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(...)); en Program.cs
// OJO: el DbContext NO se mockea en los tests. Los unitarios usan SQLite en memoria (Ayudas/BaseDeDatosEnMemoria.cs)
//      y los de integración cambian el registro en Integracion/ApiFactory.cs.

using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Domain;

namespace Transferencias.Api.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Transferencia> Transferencias => Set<Transferencia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(cuenta =>
        {
            cuenta.Property(c => c.NumeroCuenta).HasMaxLength(10).IsRequired();
            cuenta.HasIndex(c => c.NumeroCuenta).IsUnique();
            cuenta.Property(c => c.Titular).HasMaxLength(100).IsRequired();
            cuenta.Property(c => c.Email).HasMaxLength(150).IsRequired();
            cuenta.Property(c => c.Saldo).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Transferencia>(transferencia =>
        {
            transferencia.Property(t => t.Monto).HasPrecision(18, 2);
            transferencia.Property(t => t.Concepto).HasMaxLength(200);
            transferencia.HasIndex(t => new { t.CuentaOrigenId, t.FechaUtc });

            // OJO: SQLite (y datetime2 en SQL Server) devuelven la fecha con Kind Unspecified; así vuelve como UTC
            //      y el JSON sale con la "Z" al final.
            transferencia.Property(t => t.FechaUtc)
                .HasConversion(fecha => fecha, fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));

            // Dos FK a la misma tabla: Restrict para que borrar una cuenta no borre su historial.
            transferencia.HasOne<Cuenta>().WithMany().HasForeignKey(t => t.CuentaOrigenId).OnDelete(DeleteBehavior.Restrict);
            transferencia.HasOne<Cuenta>().WithMany().HasForeignKey(t => t.CuentaDestinoId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
