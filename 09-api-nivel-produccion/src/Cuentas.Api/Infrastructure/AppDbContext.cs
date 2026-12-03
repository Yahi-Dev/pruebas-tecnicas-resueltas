// PARA USAR ESTE ARCHIVO
// Qué hace: contexto de EF Core con la tabla Cuentas (índice único, precisión del saldo, enum como texto, fechas UTC).
// Dónde va: Infrastructure/
// Depende de: Domain/Cuenta.cs.
// Registrar: builder.Services.AddBaseDeDatos(builder.Configuration); (Infrastructure/BaseDeDatosExtensions.cs)

using Cuentas.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Api.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // CAMBIA AQUÍ: un DbSet por cada entidad nueva.
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cuenta>(entidad =>
        {
            entidad.ToTable("Cuentas");
            entidad.HasKey(c => c.Id);

            // OJO: el índice único es la última defensa contra números de cuenta duplicados.
            entidad.HasIndex(c => c.NumeroCuenta).IsUnique();
            entidad.Property(c => c.NumeroCuenta).HasMaxLength(10).IsRequired();
            entidad.Property(c => c.Titular).HasMaxLength(100).IsRequired();

            // Enum guardado como texto ("Ahorro" / "Corriente"): la tabla se entiende sin adivinar números.
            entidad.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(20);

            // OJO: sin HasPrecision, SQL Server avisa "No store type was specified for the decimal property 'Saldo'".
            entidad.Property(c => c.Saldo).HasPrecision(18, 2);

            // La BD devuelve el DateTime sin Kind; así sale en el JSON con "Z" (UTC).
            entidad.Property(c => c.FechaCreacion)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
    }
}
