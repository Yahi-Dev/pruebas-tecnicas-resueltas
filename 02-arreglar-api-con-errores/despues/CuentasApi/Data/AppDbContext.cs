// PARA USAR ESTE ARCHIVO
// Qué hace: DbContext de EF Core con clientes, cuentas, transacciones y auditoría, más los datos semilla.
// Dónde va: Data/
// Depende de: Models/Entidades.cs.
// Registrar: builder.Services.AddDbContext<AppDbContext>(...) en Program.cs (Scoped, ver OJO error 2 en Program.cs)

using CuentasApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CuentasApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // CAMBIA AQUÍ: un DbSet por entidad. El nombre de la propiedad es el nombre de la tabla (lo usa el SQL crudo de Buscar).
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(e => e.Property(c => c.Nombre).HasMaxLength(100));

        modelBuilder.Entity<Cuenta>(e =>
        {
            e.Property(c => c.Numero).HasMaxLength(20);
            e.HasIndex(c => c.Numero).IsUnique();
            // OJO: sin HasPrecision, EF avisa que el decimal puede truncarse en SQL Server.
            e.Property(c => c.Saldo).HasPrecision(18, 2);
            e.HasOne(c => c.Cliente).WithMany(c => c.Cuentas).HasForeignKey(c => c.ClienteId);
        });

        modelBuilder.Entity<Transaccion>(e =>
        {
            e.Property(t => t.Tipo).HasMaxLength(20);
            e.Property(t => t.Monto).HasPrecision(18, 2);
            e.HasOne(t => t.Cuenta).WithMany(c => c.Transacciones).HasForeignKey(t => t.CuentaId);
        });

        modelBuilder.Entity<Auditoria>(e => e.Property(a => a.Accion).HasMaxLength(200));

        // PASO 1: datos semilla. EnsureCreated (Program.cs) los inserta al crear la BD.
        // OJO: HasData necesita Ids fijos y valores fijos (nada de DateTime.UtcNow ni Guid.NewGuid()).
        modelBuilder.Entity<Cliente>().HasData(
            new Cliente { Id = 1, Nombre = "Ana Martínez" },
            new Cliente { Id = 2, Nombre = "Carlos Peña" },
            new Cliente { Id = 3, Nombre = "Luisa Gómez" });

        modelBuilder.Entity<Cuenta>().HasData(
            new Cuenta { Id = 1, Numero = "1001-0001", ClienteId = 1, Saldo = 15000m },
            new Cuenta { Id = 2, Numero = "1001-0002", ClienteId = 1, Saldo = 2500m },
            new Cuenta { Id = 3, Numero = "1002-0001", ClienteId = 2, Saldo = 48000m },
            new Cuenta { Id = 4, Numero = "1003-0001", ClienteId = 3, Saldo = 750m });

        var dia = new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc);
        modelBuilder.Entity<Transaccion>().HasData(
            new Transaccion { Id = 1, CuentaId = 1, Tipo = "Deposito", Monto = 20000m, Fecha = dia },
            new Transaccion { Id = 2, CuentaId = 1, Tipo = "Retiro", Monto = -3000m, Fecha = dia.AddDays(3) },
            new Transaccion { Id = 3, CuentaId = 1, Tipo = "Retiro", Monto = -1500m, Fecha = dia.AddDays(7) },
            new Transaccion { Id = 4, CuentaId = 1, Tipo = "Retiro", Monto = -500m, Fecha = dia.AddDays(10) },
            new Transaccion { Id = 5, CuentaId = 2, Tipo = "Deposito", Monto = 2500m, Fecha = dia.AddDays(1) },
            new Transaccion { Id = 6, CuentaId = 3, Tipo = "Deposito", Monto = 50000m, Fecha = dia.AddDays(2) },
            new Transaccion { Id = 7, CuentaId = 3, Tipo = "Retiro", Monto = -2000m, Fecha = dia.AddDays(5) },
            new Transaccion { Id = 8, CuentaId = 4, Tipo = "Deposito", Monto = 750m, Fecha = dia.AddDays(4) });
    }
}
