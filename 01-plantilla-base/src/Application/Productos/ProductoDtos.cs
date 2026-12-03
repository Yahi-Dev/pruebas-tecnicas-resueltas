// PARA USAR ESTE ARCHIVO
// Qué hace: contratos de entrada y salida de la API (lo que viaja en JSON). Nunca se devuelve la entidad directo.
// Dónde va: src/Application/Productos/
// Depende de: Domain/Entities/Producto.cs
// Registrar: nada.

using Domain.Entities;

namespace Application.Productos;

// CAMBIA AQUÍ: mismos campos que la entidad. El JSON sale en camelCase: { "id": 1, "nombre": "..." }
public record ProductoDto(
    int Id,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    int Stock,
    bool Activo,
    DateTime FechaCreacion)
{
    // Mapeo manual entidad -> DTO (sin AutoMapper: más simple de leer y de depurar).
    public static ProductoDto DesdeEntidad(Producto p) =>
        new(p.Id, p.Nombre, p.Descripcion, p.Precio, p.Stock, p.Activo, p.FechaCreacion);
}

// VA CONECTADO CON: ProductoValidator.cs (reglas de cada campo).
public record CrearProductoDto(string Nombre, string? Descripcion, decimal Precio, int Stock);

public record ActualizarProductoDto(string Nombre, string? Descripcion, decimal Precio, int Stock, bool Activo);
