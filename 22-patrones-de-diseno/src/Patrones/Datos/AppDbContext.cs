// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext (SQLite en memoria en la demo y en los tests) y las cuentas de ejemplo.
// Dónde va: Datos/ (en una API, Infrastructure/)
// VA CONECTADO CON: Repositorio/Repositorios.cs (los repositorios y la unidad de trabajo lo usan).

using Microsoft.EntityFrameworkCore;
using Patrones.Dominio;

namespace Patrones.Datos;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(cuenta =>
        {
            cuenta.HasIndex(c => c.Numero).IsUnique();
            cuenta.Property(c => c.Numero).HasMaxLength(10);
            cuenta.Property(c => c.Cedula).HasMaxLength(13);
            cuenta.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(10);
            cuenta.Property(c => c.Saldo).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Transaccion>(transaccion =>
        {
            transaccion.HasIndex(t => t.Referencia).IsUnique();
            transaccion.Property(t => t.Referencia).HasMaxLength(20);
            transaccion.Property(t => t.Monto).HasPrecision(18, 2);
        });
    }

    // Cédulas inventadas, con el dígito verificador correcto (el algoritmo del proyecto 27).
    public static void Sembrar(AppDbContext db)
    {
        if (db.Cuentas.Any())
            return;

        db.Cuentas.AddRange(
            new Cuenta { Numero = "1000000001", Titular = "Ana Martínez", Cedula = "001-1234567-3", Tipo = TipoCuenta.Ahorro, Saldo = 3_500m, UltimoMovimiento = new DateTime(2026, 11, 28) },
            new Cuenta { Numero = "1000000002", Titular = "Luis Rodríguez", Cedula = "402-1234567-8", Tipo = TipoCuenta.Corriente, Saldo = 32_000m, UltimoMovimiento = new DateTime(2026, 11, 30) },
            new Cuenta { Numero = "1000000003", Titular = "Carmen Peña", Cedula = "031-9876543-4", Tipo = TipoCuenta.Ahorro, Saldo = 900_000m, UltimoMovimiento = new DateTime(2026, 12, 1) },
            new Cuenta { Numero = "1000000004", Titular = "José Fernández", Cedula = "223-0045678-1", Tipo = TipoCuenta.Nomina, Saldo = 1_200m, UltimoMovimiento = new DateTime(2025, 9, 15) },
            new Cuenta { Numero = "1000000005", Titular = "Rosa Castillo", Cedula = "001-7654321-3", Tipo = TipoCuenta.Ahorro, Saldo = 2_000m, Activa = false, UltimoMovimiento = new DateTime(2025, 5, 10) });
        db.SaveChanges();
    }
}
