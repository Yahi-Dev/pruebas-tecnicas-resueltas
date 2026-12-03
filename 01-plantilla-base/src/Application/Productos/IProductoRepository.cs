// PARA USAR ESTE ARCHIVO
// Qué hace: contrato de acceso a datos de Producto. Application define la interfaz; Infrastructure la implementa.
// Dónde va: src/Application/Productos/
// Depende de: Domain/Entities/Producto.cs
// Registrar: builder.Services.AddScoped<IProductoRepository, ProductoRepository>(); en Program.cs

using Domain.Entities;

namespace Application.Productos;

public interface IProductoRepository
{
    Task<List<Producto>> ListarAsync(string? nombre, CancellationToken ct);

    Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct);

    // CAMBIA AQUÍ: la regla de unicidad de tu entidad (número de cuenta, cédula, código...).
    Task<bool> ExisteNombreAsync(string nombre, int? excluirId, CancellationToken ct);

    Task AgregarAsync(Producto producto, CancellationToken ct);

    Task ActualizarAsync(Producto producto, CancellationToken ct);

    Task EliminarAsync(Producto producto, CancellationToken ct);
}
