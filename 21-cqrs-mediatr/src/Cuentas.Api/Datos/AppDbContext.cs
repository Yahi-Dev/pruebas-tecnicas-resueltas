// PARA USAR ESTE ARCHIVO
// Qué hace: el DbContext (SQLite para correrlo sin instalar nada) y los datos de ejemplo.
// Dónde va: Datos/
// CAMBIA AQUÍ: en SQL Server, UseSqlServer en Program.cs; HasPrecision(18, 2) ya deja los montos como DECIMAL(18,2).

using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Datos;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(cuenta =>
        {
            cuenta.Property(c => c.Numero).HasMaxLength(10);
            cuenta.HasIndex(c => c.Numero).IsUnique();
            cuenta.Property(c => c.Titular).HasMaxLength(100);
            cuenta.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(10);
            cuenta.Property(c => c.Saldo).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Movimiento>(movimiento =>
        {
            movimiento.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
            movimiento.Property(m => m.Monto).HasPrecision(18, 2);
            movimiento.Property(m => m.SaldoDespues).HasPrecision(18, 2);
            movimiento.Property(m => m.Descripcion).HasMaxLength(200);
        });
    }

    public static async Task SembrarAsync(AppDbContext db)
    {
        if (await db.Cuentas.AnyAsync())
            return;

        var apertura = new DateTime(2026, 11, 2, 9, 0, 0);
        db.Cuentas.AddRange(
            CuentaConDeposito("1000000001", "Ana Martínez", TipoCuenta.Ahorro, 25_000m, apertura),
            CuentaConDeposito("1000000002", "Luis Rodríguez", TipoCuenta.Corriente, 8_500m, apertura.AddDays(3)),
            CuentaConDeposito("1000000003", "Ana Peña", TipoCuenta.Ahorro, 1_200m, apertura.AddDays(10)));
        await db.SaveChangesAsync();
    }

    private static Cuenta CuentaConDeposito(string numero, string titular, TipoCuenta tipo, decimal monto, DateTime fecha) => new()
    {
        Numero = numero,
        Titular = titular,
        Tipo = tipo,
        Saldo = monto,
        FechaApertura = fecha,
        Movimientos = [new Movimiento { Tipo = TipoMovimiento.Deposito, Monto = monto, SaldoDespues = monto, Descripcion = "Depósito de apertura", Fecha = fecha }]
    };
}
