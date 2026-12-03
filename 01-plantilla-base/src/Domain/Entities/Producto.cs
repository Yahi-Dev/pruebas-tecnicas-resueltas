// PARA USAR ESTE ARCHIVO
// Qué hace: entidad de dominio (una fila de la tabla Productos).
// Dónde va: src/Domain/Entities/
// Depende de: nada. Domain no referencia a ningún otro proyecto.
// Registrar: el DbSet en Infrastructure/Persistence/AppDbContext.cs (nueva-entidad.ps1 lo hace solo).

namespace Domain.Entities;

public class Producto
{
    public int Id { get; set; }

    // CAMBIA AQUÍ: los campos de tu entidad. Si cambias campos, toca también:
    // ProductoDtos.cs, ProductoValidator.cs, ProductoConfiguration.cs y el mapeo en ProductoService.cs.
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public int Stock { get; set; }

    public bool Activo { get; set; } = true;

    // OJO: fechas siempre en UTC; se convierten a hora local solo al mostrarlas.
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}
