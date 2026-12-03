// PARA USAR ESTE ARCHIVO
// Qué hace: implementación con EF Core de IProductoRepository (consultas y guardado).
// Dónde va: src/Infrastructure/Repositories/
// Depende de: AppDbContext, Application/Productos/IProductoRepository.cs
// Registrar: builder.Services.AddScoped<IProductoRepository, ProductoRepository>(); en Program.cs

using Application.Productos;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly AppDbContext _db;

    public ProductoRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Producto>> ListarAsync(string? nombre, CancellationToken ct)
    {
        // OJO: AsNoTracking en lecturas: EF no guarda copia para detectar cambios, es más rápido.
        var consulta = _db.Productos.AsNoTracking();

        // OJO: el Where va ANTES del ToListAsync para que el filtro se haga en SQL y no en memoria.
        // En SQLite Contains distingue mayúsculas; en SQL Server depende de la collation (normalmente no).
        if (!string.IsNullOrWhiteSpace(nombre))
            consulta = consulta.Where(p => p.Nombre.Contains(nombre));

        return consulta.OrderBy(p => p.Nombre).ToListAsync(ct);
    }

    // Sin AsNoTracking: esta entidad se modifica después (actualizar/eliminar).
    public Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct) =>
        _db.Productos.FirstOrDefaultAsync(p => p.Id == id, ct);

    // CAMBIA AQUÍ: el campo único de tu entidad.
    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct) =>
        _db.Productos.AnyAsync(p => p.Nombre == nombre && (excluirId == null || p.Id != excluirId), ct);

    public async Task AgregarAsync(Producto producto, CancellationToken ct)
    {
        _db.Productos.Add(producto);
        await _db.SaveChangesAsync(ct);   // después de guardar, producto.Id ya tiene el valor de la base
    }

    // La entidad viene trackeada desde ObtenerPorIdAsync: basta con guardar los cambios.
    public Task ActualizarAsync(Producto producto, CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task EliminarAsync(Producto producto, CancellationToken ct)
    {
        _db.Productos.Remove(producto);
        await _db.SaveChangesAsync(ct);
    }
}
