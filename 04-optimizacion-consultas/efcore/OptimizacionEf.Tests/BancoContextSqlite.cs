// SQLite guarda decimal como texto y no sabe sumarlo ni multiplicarlo ("SQLite cannot apply aggregate operator 'Sum'
// on expressions of type 'decimal'"). Solo para los tests, este contexto lo guarda como double.
// En SQL Server (el de verdad) se usa BancoContext tal cual.

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OptimizacionEf.Modelo;

namespace OptimizacionEf.Tests;

public class BancoContextSqlite : BancoContext
{
    public BancoContextSqlite(DbContextOptions<BancoContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var decimales = modelBuilder.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties())
            .Where(p => p.ClrType == typeof(decimal));

        foreach (var propiedad in decimales)
            propiedad.SetValueConverter(new ValueConverter<decimal, double>(v => (double)v, v => (decimal)v));
    }
}
