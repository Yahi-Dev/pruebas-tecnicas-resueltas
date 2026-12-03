// PARA USAR ESTE ARCHIVO
// Qué hace: mapeo de Producto a la tabla (largos, precisión, índices). Mantiene la entidad limpia de atributos.
// Dónde va: src/Infrastructure/Persistence/Configurations/
// Depende de: Domain/Entities/Producto.cs
// Registrar: nada. AppDbContext usa ApplyConfigurationsFromAssembly y la encuentra sola.

using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        // CAMBIA AQUÍ: nombre de la tabla y reglas de cada columna.
        builder.ToTable("Productos");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
        builder.HasIndex(p => p.Nombre).IsUnique();

        builder.Property(p => p.Descripcion).HasMaxLength(500);

        // OJO: decimal sin precisión da warning y en SQL Server puede truncar. Dinero = (18, 2).
        builder.Property(p => p.Precio).HasPrecision(18, 2);
    }
}
