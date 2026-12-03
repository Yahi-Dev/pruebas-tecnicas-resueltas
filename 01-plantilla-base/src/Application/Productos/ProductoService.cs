// PARA USAR ESTE ARCHIVO
// Qué hace: lógica de negocio de Producto: valida, aplica reglas (nombre único) y usa el repositorio.
// Dónde va: src/Application/Productos/
// Depende de: IProductoRepository, los validadores de ProductoValidator.cs, Common/Result.cs
// Registrar: builder.Services.AddScoped<IProductoService, ProductoService>(); en Program.cs
//            (nueva-entidad.ps1 lo agrega solo para las entidades nuevas).

using Application.Common;
using Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Application.Productos;

public class ProductoService : IProductoService
{
    private readonly IProductoRepository _repositorio;
    private readonly IValidator<CrearProductoDto> _validadorCrear;
    private readonly IValidator<ActualizarProductoDto> _validadorActualizar;
    private readonly ILogger<ProductoService> _logger;

    // SIN ESTO NO FUNCIONA: todo lo que pide este constructor tiene que estar registrado en DI.
    // Si falta el repositorio: "Unable to resolve service for type 'Application.Productos.IProductoRepository'".
    public ProductoService(
        IProductoRepository repositorio,
        IValidator<CrearProductoDto> validadorCrear,
        IValidator<ActualizarProductoDto> validadorActualizar,
        ILogger<ProductoService> logger)
    {
        _repositorio = repositorio;
        _validadorCrear = validadorCrear;
        _validadorActualizar = validadorActualizar;
        _logger = logger;
    }

    public async Task<List<ProductoDto>> ListarAsync(string? nombre, CancellationToken ct)
    {
        var productos = await _repositorio.ListarAsync(nombre, ct);
        return productos.Select(ProductoDto.DesdeEntidad).ToList();
    }

    public async Task<Result<ProductoDto>> ObtenerAsync(int id, CancellationToken ct)
    {
        var producto = await _repositorio.ObtenerPorIdAsync(id, ct);
        if (producto is null)
            return Error.NoEncontrado($"No existe Producto con id {id}.");

        return ProductoDto.DesdeEntidad(producto);
    }

    public async Task<Result<ProductoDto>> CrearAsync(CrearProductoDto dto, CancellationToken ct)
    {
        // PASO 1: validar formato (campos obligatorios, rangos).
        var validacion = await _validadorCrear.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
            return Error.Validacion(validacion.ToDictionary());

        // PASO 2: reglas de negocio que necesitan la base de datos.
        // CAMBIA AQUÍ: la regla de unicidad de tu entidad.
        if (await _repositorio.ExisteNombreAsync(dto.Nombre.Trim(), null, ct))
            return Error.Conflicto($"Ya existe Producto con el nombre '{dto.Nombre}'.");

        // PASO 3: crear la entidad y guardar.
        // CAMBIA AQUÍ: mapeo DTO -> entidad.
        var producto = new Producto
        {
            Nombre = dto.Nombre.Trim(),
            Descripcion = dto.Descripcion,
            Precio = dto.Precio,
            Stock = dto.Stock
        };
        await _repositorio.AgregarAsync(producto, ct);

        _logger.LogInformation("Producto {ProductoId} creado", producto.Id);
        return ProductoDto.DesdeEntidad(producto);
    }

    public async Task<Result> ActualizarAsync(int id, ActualizarProductoDto dto, CancellationToken ct)
    {
        var validacion = await _validadorActualizar.ValidateAsync(dto, ct);
        if (!validacion.IsValid)
            return Error.Validacion(validacion.ToDictionary());

        var producto = await _repositorio.ObtenerPorIdAsync(id, ct);
        if (producto is null)
            return Error.NoEncontrado($"No existe Producto con id {id}.");

        if (await _repositorio.ExisteNombreAsync(dto.Nombre.Trim(), id, ct))
            return Error.Conflicto($"Ya existe Producto con el nombre '{dto.Nombre}'.");

        // CAMBIA AQUÍ: campos que se pueden actualizar.
        // OJO: se modifica la entidad que ya está cargada (tracked); no hace falta llamar a Update().
        producto.Nombre = dto.Nombre.Trim();
        producto.Descripcion = dto.Descripcion;
        producto.Precio = dto.Precio;
        producto.Stock = dto.Stock;
        producto.Activo = dto.Activo;
        await _repositorio.ActualizarAsync(producto, ct);

        _logger.LogInformation("Producto {ProductoId} actualizado", id);
        return Result.Ok();
    }

    public async Task<Result> EliminarAsync(int id, CancellationToken ct)
    {
        var producto = await _repositorio.ObtenerPorIdAsync(id, ct);
        if (producto is null)
            return Error.NoEncontrado($"No existe Producto con id {id}.");

        // OJO: en un banco casi nunca se borra de verdad; lo normal es Activo = false (borrado lógico).
        await _repositorio.EliminarAsync(producto, ct);

        _logger.LogInformation("Producto {ProductoId} eliminado", id);
        return Result.Ok();
    }
}
