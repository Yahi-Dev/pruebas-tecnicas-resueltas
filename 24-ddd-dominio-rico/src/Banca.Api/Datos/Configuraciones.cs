// PARA USAR ESTE ARCHIVO
// Qué hace: cómo se guarda el agregado Cuenta: la tabla Cuentas, la tabla Movimientos y Dinero como columnas.
// Dónde va: Banca.Api/Datos/ (BancaDbContext las aplica todas con ApplyConfigurationsFromAssembly).
// Por qué ComplexProperty para Dinero: un value object no tiene identidad ni tabla propia. EF Core 8 lo guarda como
//           columnas del dueño (Saldo_Monto y Saldo_Moneda) y lo compara por valor. OwnsOne lo trataría como una
//           entidad escondida con su propia llave (ver el README).

using Banca.Domain.Comun;
using Banca.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Banca.Api.Datos;

public class CuentaConfiguration : IEntityTypeConfiguration<Cuenta>
{
    public void Configure(EntityTypeBuilder<Cuenta> builder)
    {
        builder.ToTable("Cuentas");
        builder.Property(c => c.Numero).HasMaxLength(10);
        builder.HasIndex(c => c.Numero).IsUnique();
        builder.Property(c => c.Titular).HasMaxLength(100);
        builder.Property(c => c.Estado).HasConversion<string>().HasMaxLength(10);

        // SIN ESTO NO FUNCIONA: sin ComplexProperty, EF Core toma a Dinero por una entidad y falla al arrancar:
        // "No suitable constructor was found for entity type 'Dinero'. ... Cannot bind 'monto', 'moneda' ..."
        builder.ComplexProperty(c => c.Saldo, ConfiguracionDinero.Aplicar);

        // "CuentaId" es una shadow property: existe en la tabla Movimientos y para EF Core, pero no en la clase.
        // OJO: sin IsRequired, una shadow FK sale opcional ("CuentaId" INTEGER NULL, sin borrado en cascada) y podría
        //      quedar un movimiento sin cuenta.
        builder.HasMany(c => c.Movimientos).WithOne().HasForeignKey("CuentaId").IsRequired();
        builder.Navigation(c => c.Movimientos).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Los eventos se publican y se descartan: no son columnas. EF Core igual no los tomaría; así queda escrito.
        builder.Ignore(c => c.Eventos);
    }
}

public class MovimientoConfiguration : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> builder)
    {
        builder.ToTable("Movimientos");
        builder.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(25);
        builder.Property(m => m.Concepto).HasMaxLength(200);
        builder.ComplexProperty(m => m.Monto, ConfiguracionDinero.Aplicar);
        builder.ComplexProperty(m => m.SaldoDespues, ConfiguracionDinero.Aplicar);
    }
}

// Lo mismo para cada Dinero del modelo: decimales y la moneda como texto ("DOP").
public static class ConfiguracionDinero
{
    // SIN ESTO NO FUNCIONA: Monto y Moneda no tienen setter, así que EF Core no los toma solo; hay que nombrarlos.
    // Si no: "No suitable constructor was found for entity type 'Cuenta.Saldo#Dinero'. ... Cannot bind 'monto', 'moneda'".
    public static void Aplicar(ComplexPropertyBuilder<Dinero> dinero)
    {
        dinero.Property(d => d.Monto).HasPrecision(18, 2);
        dinero.Property(d => d.Moneda).HasConversion<string>().HasMaxLength(3);
    }
}
