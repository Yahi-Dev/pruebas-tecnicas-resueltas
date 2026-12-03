// PARA USAR ESTE ARCHIVO
// Qué hace: la implementación de ICuentaRepository con EF Core. Es el único lugar con consultas a la base.
// Dónde va: Cuentas.Infrastructure/Repositorios/
// Registrar: lo hace AddInfrastructure() (DependencyInjection.cs de esta capa).
// VA CONECTADO CON: Cuentas.Application/Abstracciones/ICuentaRepository.cs (la interfaz que cumple).

using Cuentas.Application.Abstracciones;
using Cuentas.Domain.Cuentas;
using Cuentas.Infrastructure.Datos;
using Microsoft.EntityFrameworkCore;

namespace Cuentas.Infrastructure.Repositorios;

public class CuentaRepository(AppDbContext db) : ICuentaRepository
{
    public Task<Cuenta?> ObtenerAsync(int id, CancellationToken ct = default) =>
        db.Cuentas.FirstOrDefaultAsync(c => c.Id == id, ct);

    // Include filtrado: solo los últimos N movimientos, no todos. AsNoTracking porque solo se va a mostrar.
    public Task<Cuenta?> ObtenerConUltimosMovimientosAsync(int id, int cantidad, CancellationToken ct = default) =>
        db.Cuentas
            .AsNoTracking()
            .Include(c => c.Movimientos.OrderByDescending(m => m.Id).Take(cantidad))
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    // (string?) para que una tabla vacía devuelva null en vez de lanzar "Sequence contains no elements".
    public Task<string?> UltimoNumeroAsync(CancellationToken ct = default) =>
        db.Cuentas.MaxAsync(c => (string?)c.Numero, ct);

    public async Task<(IReadOnlyList<Cuenta> Cuentas, int Total)> ListarAsync(string? titular, int pagina, int tamanoPagina,
        CancellationToken ct = default)
    {
        var consulta = db.Cuentas.AsNoTracking();
        // OJO: % y _ que escriba el usuario funcionan como comodines de LIKE.
        if (!string.IsNullOrWhiteSpace(titular))
            consulta = consulta.Where(c => EF.Functions.Like(c.Titular, $"%{titular.Trim()}%"));

        var total = await consulta.CountAsync(ct);
        var cuentas = await consulta
            .OrderBy(c => c.Numero)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(ct);
        return (cuentas, total);
    }

    public void Agregar(Cuenta cuenta) => db.Cuentas.Add(cuenta);

    public Task GuardarCambiosAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
