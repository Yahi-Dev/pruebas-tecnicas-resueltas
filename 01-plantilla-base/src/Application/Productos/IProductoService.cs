// PARA USAR ESTE ARCHIVO
// Qué hace: contrato de la lógica de negocio de Producto. El controller solo conoce esta interfaz.
// Dónde va: src/Application/Productos/
// Depende de: ProductoDtos.cs, Common/Result.cs
// Registrar: builder.Services.AddScoped<IProductoService, ProductoService>(); en Program.cs

using Application.Common;

namespace Application.Productos;

public interface IProductoService
{
    Task<List<ProductoDto>> ListarAsync(string? nombre, CancellationToken ct);

    Task<Result<ProductoDto>> ObtenerAsync(int id, CancellationToken ct);

    Task<Result<ProductoDto>> CrearAsync(CrearProductoDto dto, CancellationToken ct);

    Task<Result> ActualizarAsync(int id, ActualizarProductoDto dto, CancellationToken ct);

    Task<Result> EliminarAsync(int id, CancellationToken ct);
}
