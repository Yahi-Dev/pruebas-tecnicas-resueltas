// PARA USAR ESTE ARCHIVO
// Qué hace: cómo se guarda Cuenta: tabla, largos, índice único del número, decimales y la relación con Movimientos.
// Dónde va: Cuentas.Infrastructure/Datos/Configuraciones/ (AppDbContext las aplica todas solo)
// Por qué aquí y no con atributos en la entidad: así Domain no depende de EF Core.

using Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cuentas.Infrastructure.Datos.Configuraciones;

public class CuentaConfiguration : IEntityTypeConfiguration<Cuenta>
{
    public void Configure(EntityTypeBuilder<Cuenta> builder)
    {
        builder.ToTable("Cuentas");
        builder.Property(c => c.Numero).HasMaxLength(10);
        builder.HasIndex(c => c.Numero).IsUnique();
        builder.Property(c => c.Titular).HasMaxLength(100);
        builder.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(10);
        builder.Property(c => c.Saldo).HasPrecision(18, 2);

        // Movimientos es de solo lectura (IReadOnlyCollection): nadie agrega un movimiento sin pasar por Depositar o
        // Retirar. EF Core guarda y llena la lista privada _movimientos, que encuentra por el nombre (_ + la propiedad
        // en camelCase); la segunda línea le dice que vaya siempre directo a ese campo.
        // OJO: si renombras la lista, al arrancar sale "No backing field was found for property 'Cuenta.Movimientos'.
        //      Name the backing field so that it is discovered by convention, ...". Se arregla con .HasField("_nombre").
        builder.HasMany(c => c.Movimientos).WithOne().HasForeignKey(m => m.CuentaId);
        builder.Navigation(c => c.Movimientos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class MovimientoConfiguration : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> builder)
    {
        builder.ToTable("Movimientos");
        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(10);
        builder.Property(m => m.Monto).HasPrecision(18, 2);
        builder.Property(m => m.SaldoDespues).HasPrecision(18, 2);
        builder.Property(m => m.Descripcion).HasMaxLength(200);
    }
}
