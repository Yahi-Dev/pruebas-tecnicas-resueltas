// PARA USAR ESTE ARCHIVO
// Qué hace: DbContext con Cuentas y Movimientos, datos semilla y el ajuste de RowVersion para que la concurrencia funcione en SQLite.
// Dónde va: Infrastructure/
// Depende de: Domain/Cuenta.cs, Domain/Movimiento.cs y los paquetes Microsoft.EntityFrameworkCore.Sqlite / .SqlServer 8.0.34.
// Registrar: builder.Services.AddDbContext<AppDbContext>(...) en Program.cs (ahí está el switch Sqlite/SqlServer).

using Microsoft.EntityFrameworkCore;
using Transferencias.Api.Domain;

namespace Transferencias.Api.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(cuenta =>
        {
            cuenta.Property(c => c.Numero).HasMaxLength(20);
            cuenta.HasIndex(c => c.Numero).IsUnique();
            cuenta.Property(c => c.Titular).HasMaxLength(100);
            cuenta.Property(c => c.Saldo).HasPrecision(18, 2);

            // OJO: SQLite no tiene rowversion: la base nunca cambiaría el valor y el conflicto no se detectaría.
            // Aquí queda como token de concurrencia normal (el valor lo pone EF, no la base) y en SaveChanges
            // se le asigna uno nuevo. En SQL Server no se toca: [Timestamp] ya crea una columna rowversion.
            if (Database.IsSqlite())
            {
                cuenta.Property(c => c.RowVersion).IsConcurrencyToken().ValueGeneratedNever();
            }

            // CAMBIA AQUÍ: datos semilla. EnsureCreated los inserta al crear la base (los tests cuentan con estos saldos).
            cuenta.HasData(
                new Cuenta { Id = 1, Numero = "001-000001", Titular = "Ana Martínez", Saldo = 10_000m },
                new Cuenta { Id = 2, Numero = "001-000002", Titular = "Luis Rodríguez", Saldo = 5_000m },
                new Cuenta { Id = 3, Numero = "001-000003", Titular = "Carmen Peña", Saldo = 0m });
        });

        modelBuilder.Entity<Movimiento>(movimiento =>
        {
            movimiento.Property(m => m.Monto).HasPrecision(18, 2);
            movimiento.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10); // guarda "Debito"/"Credito"
            movimiento.Property(m => m.Descripcion).HasMaxLength(200);
            movimiento.HasIndex(m => m.Referencia);

            // OJO: la base no guarda el Kind del DateTime; al leer se marca como UTC para que el JSON salga con "Z".
            movimiento.Property(m => m.Fecha)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            movimiento.HasOne<Cuenta>()
                .WithMany()
                .HasForeignKey(m => m.CuentaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ActualizarRowVersionSiEsSqlite();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ActualizarRowVersionSiEsSqlite();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // VA CONECTADO CON: el if (Database.IsSqlite()) de OnModelCreating.
    // SIN ESTO NO FUNCIONA la concurrencia en SQLite: no sale ningún error, pero dos operaciones a la vez
    // se pisan el saldo (la última escritura gana y se pierde dinero).
    private void ActualizarRowVersionSiEsSqlite()
    {
        if (!Database.IsSqlite())
            return;

        foreach (var entrada in ChangeTracker.Entries<Cuenta>())
        {
            if (entrada.State is EntityState.Added or EntityState.Modified)
            {
                // El valor ORIGINAL (el que se leyó) va en el WHERE; el nuevo es el que queda guardado.
                entrada.Property(c => c.RowVersion).CurrentValue = Guid.NewGuid().ToByteArray();
            }
        }
    }
}
