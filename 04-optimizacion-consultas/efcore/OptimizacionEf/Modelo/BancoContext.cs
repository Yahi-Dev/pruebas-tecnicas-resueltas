// PARA USAR ESTE ARCHIVO
// Qué hace: entidades y DbContext mapeados a las tablas que crea sql/01-crear-base-y-tablas.sql (Clientes, Cuentas,
//           Transacciones), más un interceptor que cuenta cuántos comandos SQL manda EF (para ver el N+1).
// Dónde va: OptimizacionEf/Modelo/
// Depende de: Microsoft.EntityFrameworkCore.SqlServer (y Sqlite para los tests).
// Registrar: en una API sería builder.Services.AddDbContext<BancoContext>(o => o.UseSqlServer(cadena));

using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OptimizacionEf.Modelo;

public class Cliente
{
    public int ClienteId { get; set; }
    public string Documento { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Email { get; set; }
    public string Ciudad { get; set; } = "";
    public DateTime FechaRegistro { get; set; }
    public List<Cuenta> Cuentas { get; set; } = [];
}

public class Cuenta
{
    public int CuentaId { get; set; }
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public string NumeroCuenta { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Moneda { get; set; } = "";
    public decimal Saldo { get; set; }
    public DateTime FechaApertura { get; set; }
    public List<Transaccion> Transacciones { get; set; } = [];
    public List<Transaccion> TransaccionesRecibidas { get; set; } = [];
}

public class Transaccion
{
    public long TransaccionId { get; set; }
    public int CuentaId { get; set; }
    public Cuenta Cuenta { get; set; } = null!;
    public int? CuentaDestinoId { get; set; }
    public Cuenta? CuentaDestino { get; set; }
    public string Tipo { get; set; } = "";
    public decimal Monto { get; set; }
    public DateTime Fecha { get; set; }
    public string Descripcion { get; set; } = "";
}

public class BancoContext : DbContext
{
    public BancoContext(DbContextOptions<BancoContext> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(e =>
        {
            // OJO: las columnas son VARCHAR en la tabla. Sin IsUnicode(false) EF manda los parámetros como NVARCHAR
            // y SQL Server convierte la columna en cada fila (CONVERT_IMPLICIT): Scan en vez de Seek (CASO 6 del SQL).
            e.Property(c => c.Documento).IsUnicode(false).HasMaxLength(11);
            e.Property(c => c.Email).IsUnicode(false).HasMaxLength(100);
            e.Property(c => c.Nombre).HasMaxLength(100);
            e.Property(c => c.Ciudad).HasMaxLength(50);
        });

        modelBuilder.Entity<Cuenta>(e =>
        {
            e.Property(c => c.NumeroCuenta).IsUnicode(false).HasMaxLength(10);
            e.Property(c => c.Tipo).IsUnicode(false).HasMaxLength(10);
            e.Property(c => c.Moneda).IsUnicode(false).HasMaxLength(3).IsFixedLength();
            e.Property(c => c.Saldo).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Transaccion>(e =>
        {
            e.Property(t => t.Tipo).IsUnicode(false).HasMaxLength(15);
            e.Property(t => t.Monto).HasPrecision(18, 2);
            e.Property(t => t.Descripcion).HasMaxLength(200);

            // Dos relaciones hacia Cuenta (origen y destino): hay que decirle a EF cuál es cuál.
            e.HasOne(t => t.Cuenta).WithMany(c => c.Transacciones).HasForeignKey(t => t.CuentaId);
            e.HasOne(t => t.CuentaDestino).WithMany(c => c.TransaccionesRecibidas).HasForeignKey(t => t.CuentaDestinoId);
        });
    }
}

// Cuenta los comandos que llegan a la base de datos. Con esto se demuestra el N+1 en números (y en un test).
public class ContadorDeComandos : DbCommandInterceptor
{
    private int _comandos;

    public int Comandos => _comandos;

    public void Reiniciar() => Interlocked.Exchange(ref _comandos, 0);

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Interlocked.Increment(ref _comandos);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _comandos);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _comandos);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _comandos);
        return ValueTask.FromResult(result);
    }
}
